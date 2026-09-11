using Microsoft.Extensions.Logging;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Enum;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.Business.Concrete
{
    public class ProgressRollupService : IProgressRollupService
    {
        // The chain only runs one way - an assigned objective is always created
        // after the key result it serves - so each pass settles one more level.
        // This is a guard against a bad row, not a depth anyone should reach.
        private const int MaxRecalculationPasses = 10;

        // A cancelled objective was given up: it keeps its own figure, but stops
        // counting towards anything above it.
        private const int CancelledStatus = (int)OkrStatus.Vazgecildi;

        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly ICompanyObjectiveOkrObjectiveDal _linkDal;
        private readonly IKeyResultOkrObjectiveDal _assignmentDal;
        private readonly IPeriodDal _periodDal;
        private readonly ILogger<ProgressRollupService> _logger;

        public ProgressRollupService(
            IKeyResultDal keyResultDal,
            IOkrObjectiveDal objectiveDal,
            ICompanyObjectiveDal companyObjectiveDal,
            ICompanyObjectiveOkrObjectiveDal linkDal,
            IKeyResultOkrObjectiveDal assignmentDal,
            IPeriodDal periodDal,
            ILogger<ProgressRollupService> logger)
        {
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _companyObjectiveDal = companyObjectiveDal;
            _linkDal = linkDal;
            _assignmentDal = assignmentDal;
            _periodDal = periodDal;
            _logger = logger;
        }

        public Task RecalculateForObjectiveAsync(int okrObjectiveId) =>
            RecalculateObjectiveAsync(okrObjectiveId, []);

        public Task RecalculateForKeyResultAsync(int keyResultId) =>
            RecalculateKeyResultAsync(keyResultId, []);

        public async Task RecalculateForCompanyObjectiveAsync(int companyObjectiveId)
        {
            var companyObjective = await _companyObjectiveDal.GetAsync(co => co.Id == companyObjectiveId);
            if (companyObjective is null)
            {
                return;
            }

            var links = await _linkDal.GetAllAsync(l => l.CompanyObjectiveId == companyObjectiveId && l.IsActive);
            if (links.Count == 0)
            {
                return;
            }

            var objectiveIds = links.Select(l => l.ObjectiveId).ToList();
            var objectives = await _objectiveDal.GetAllAsync(o =>
                objectiveIds.Contains(o.Id) && o.IsActive && o.StatusId != CancelledStatus);

            if (objectives.Count == 0)
            {
                return;
            }

            var progress = CompanyObjectiveProgressFrom(objectives);

            if (companyObjective.Progress != progress)
            {
                companyObjective.Progress = progress;
                companyObjective.UpdatedDate = DateTime.UtcNow;
                await _companyObjectiveDal.UpdateAsync(companyObjective);
            }
        }

        public async Task<int> RecalculateAllAsync()
        {
            // A closed period keeps the figures it was closed with; that is what
            // closing it promised.
            var closedPeriodIds = (await _periodDal.GetAllAsync(p => p.IsClosed))
                .Select(p => (int?)p.Id)
                .ToHashSet();

            var objectives = await _objectiveDal.GetAllAsync(o => o.IsActive);
            var objectivesById = objectives.ToDictionary(o => o.Id);

            var keyResults = await _keyResultDal.GetAllAsync(kr => kr.IsActive);
            var keyResultIds = keyResults.Select(kr => kr.Id).ToHashSet();
            var keyResultsByObjective = keyResults
                .GroupBy(kr => kr.OkrObjectiveId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var corrected = 0;

            // An assignment with a deleted end would keep a key result derived from
            // nothing. Deletes close their assignments; this closes older ones.
            var assignments = new List<KeyResultOkrObjective>();
            foreach (var assignment in await _assignmentDal.GetAllAsync(a => a.IsActive))
            {
                if (assignment.KeyResultId is int keyResultId &&
                    keyResultIds.Contains(keyResultId) &&
                    objectivesById.ContainsKey(assignment.ObjectiveId))
                {
                    assignments.Add(assignment);
                    continue;
                }

                await _assignmentDal.DeleteAsync(assignment);
                corrected++;
            }

            var assignedObjectiveIds = assignments
                .GroupBy(a => a.KeyResultId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(a => a.ObjectiveId).ToList());

            var changedKeyResults = new HashSet<int>();
            var changedObjectives = new HashSet<int>();

            // Assigned key results read objectives, which read key results in turn;
            // repeat until a pass changes nothing.
            for (var pass = 0; pass < MaxRecalculationPasses; pass++)
            {
                var changed = false;

                foreach (var keyResult in keyResults)
                {
                    if (!assignedObjectiveIds.TryGetValue(keyResult.Id, out var takers) ||
                        !objectivesById.TryGetValue(keyResult.OkrObjectiveId, out var owner) ||
                        closedPeriodIds.Contains(owner.PeriodId))
                    {
                        continue;
                    }

                    var counting = takers.Select(id => objectivesById[id]).Where(Counts).ToList();
                    if (counting.Count == 0)
                    {
                        continue;
                    }

                    var progress = AssignedKeyResultProgressFrom(counting);
                    if (keyResult.Progress != progress)
                    {
                        keyResult.Progress = progress;
                        keyResult.UpdatedDate = DateTime.UtcNow;
                        await _keyResultDal.UpdateAsync(keyResult);
                        changedKeyResults.Add(keyResult.Id);
                        changed = true;
                    }
                }

                foreach (var objective in objectives)
                {
                    if (closedPeriodIds.Contains(objective.PeriodId) ||
                        !keyResultsByObjective.TryGetValue(objective.Id, out var own))
                    {
                        continue;
                    }

                    var progress = ObjectiveProgressFrom(own);
                    if (objective.Progress != progress)
                    {
                        objective.Progress = progress;
                        objective.UpdatedDate = DateTime.UtcNow;
                        await _objectiveDal.UpdateAsync(objective);
                        changedObjectives.Add(objective.Id);
                        changed = true;
                    }
                }

                if (!changed)
                {
                    break;
                }
            }

            corrected += changedKeyResults.Count + changedObjectives.Count;

            // Objectives first, so the company figures read the corrected ones.
            var companyObjectives = await _companyObjectiveDal.GetAllAsync(co => co.IsActive);
            var companyObjectiveIds = companyObjectives.Select(co => co.Id).ToHashSet();

            // A link with a deleted end keeps a company objective looking derived
            // with nothing to derive it from, so its figure could neither move nor
            // be edited. Deletes close their links now; this closes older ones.
            var links = new List<CompanyObjectiveOkrObjective>();
            foreach (var link in await _linkDal.GetAllAsync(l => l.IsActive))
            {
                if (objectivesById.ContainsKey(link.ObjectiveId) && companyObjectiveIds.Contains(link.CompanyObjectiveId))
                {
                    links.Add(link);
                    continue;
                }

                await _linkDal.DeleteAsync(link);
                corrected++;
            }

            var linkedObjectiveIds = links
                .GroupBy(l => l.CompanyObjectiveId)
                .ToDictionary(g => g.Key, g => g.Select(l => l.ObjectiveId).ToList());

            foreach (var companyObjective in companyObjectives)
            {
                if (closedPeriodIds.Contains(companyObjective.PeriodId) ||
                    !linkedObjectiveIds.TryGetValue(companyObjective.Id, out var objectiveIds))
                {
                    continue;
                }

                var linked = objectiveIds
                    .Where(objectivesById.ContainsKey)
                    .Select(id => objectivesById[id])
                    .Where(Counts)
                    .ToList();

                if (linked.Count == 0)
                {
                    continue;
                }

                var progress = CompanyObjectiveProgressFrom(linked);
                if (companyObjective.Progress != progress)
                {
                    companyObjective.Progress = progress;
                    companyObjective.UpdatedDate = DateTime.UtcNow;
                    await _companyObjectiveDal.UpdateAsync(companyObjective);
                    corrected++;
                }
            }

            return corrected;
        }

        public async Task<bool> ObjectiveProgressIsDerivedAsync(int okrObjectiveId) =>
            (await _keyResultDal.GetAllAsync(kr => kr.OkrObjectiveId == okrObjectiveId && kr.IsActive)).Count > 0;

        public async Task<bool> KeyResultProgressIsDerivedAsync(int keyResultId) =>
            (await AssignedProgressAsync(keyResultId)) is not null;

        public async Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId) =>
            (await CompanyObjectivesWithDerivedProgressAsync([companyObjectiveId])).Count > 0;

        public async Task<IReadOnlySet<int>> CompanyObjectivesWithDerivedProgressAsync(IReadOnlyCollection<int> companyObjectiveIds)
        {
            var ids = companyObjectiveIds.ToList();
            var links = await _linkDal.GetAllAsync(l => ids.Contains(l.CompanyObjectiveId) && l.IsActive);
            var objectiveIds = links.Select(l => l.ObjectiveId).Distinct().ToList();

            var counting = (await _objectiveDal.GetAllAsync(o =>
                    objectiveIds.Contains(o.Id) && o.IsActive && o.StatusId != CancelledStatus))
                .Select(o => o.Id)
                .ToHashSet();

            return links
                .Where(l => counting.Contains(l.ObjectiveId))
                .Select(l => l.CompanyObjectiveId)
                .ToHashSet();
        }

        private async Task RecalculateObjectiveAsync(int okrObjectiveId, HashSet<int> visited)
        {
            // Objectives can feed key results that feed other objectives. Visiting
            // each once keeps a malformed chain from looping.
            if (!visited.Add(okrObjectiveId))
            {
                return;
            }

            var objective = await _objectiveDal.GetAsync(o => o.Id == okrObjectiveId);
            if (objective is null)
            {
                return;
            }

            var keyResults = await _keyResultDal.GetAllAsync(kr => kr.OkrObjectiveId == okrObjectiveId && kr.IsActive);

            // An objective with no key results is tracked by hand; leave it alone.
            if (keyResults.Count > 0)
            {
                var progress = ObjectiveProgressFrom(keyResults);

                if (objective.Progress != progress)
                {
                    objective.Progress = progress;
                    objective.UpdatedDate = DateTime.UtcNow;
                    await _objectiveDal.UpdateAsync(objective);
                }
            }

            await RecalculateCompanyObjectivesLinkedToAsync(okrObjectiveId);
            await RecalculateKeyResultsAssignedToAsync(okrObjectiveId, visited);
        }

        private async Task RecalculateKeyResultAsync(int keyResultId, HashSet<int> visited)
        {
            var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == keyResultId && kr.IsActive);
            if (keyResult is null || await ObjectiveIsInClosedPeriodAsync(keyResult.OkrObjectiveId))
            {
                return;
            }

            // Nobody holds it any more: it is tracked by hand from its last value.
            var progress = await AssignedProgressAsync(keyResultId);
            if (progress is null || keyResult.Progress == progress)
            {
                return;
            }

            keyResult.Progress = progress;
            keyResult.UpdatedDate = DateTime.UtcNow;
            await _keyResultDal.UpdateAsync(keyResult);

            await RecalculateObjectiveAsync(keyResult.OkrObjectiveId, visited);
        }

        private async Task<int?> AssignedProgressAsync(int keyResultId)
        {
            var objectiveIds = (await _assignmentDal.GetAllAsync(a => a.KeyResultId == keyResultId && a.IsActive))
                .Select(a => a.ObjectiveId)
                .ToList();

            if (objectiveIds.Count == 0)
            {
                return null;
            }

            var takers = await _objectiveDal.GetAllAsync(o =>
                objectiveIds.Contains(o.Id) && o.IsActive && o.StatusId != CancelledStatus);

            return takers.Count == 0 ? null : AssignedKeyResultProgressFrom(takers);
        }

        private async Task<bool> ObjectiveIsInClosedPeriodAsync(int okrObjectiveId)
        {
            var objective = await _objectiveDal.GetAsync(o => o.Id == okrObjectiveId);
            if (objective?.PeriodId is not int periodId)
            {
                return false;
            }

            return (await _periodDal.GetAsync(p => p.Id == periodId))?.IsClosed == true;
        }

        /// <summary>
        /// Weighted by each key result's share. Every key result carries at least
        /// 1, so the total is never zero and equal weights give the plain average.
        /// </summary>
        private static int ObjectiveProgressFrom(IReadOnlyCollection<KeyResult> keyResults)
        {
            var totalWeight = keyResults.Sum(kr => Math.Max(kr.Weight, 1));

            return (int)Math.Round(
                keyResults.Sum(kr => (double)(kr.Progress ?? 0) * Math.Max(kr.Weight, 1)) / totalWeight);
        }

        /// <summary>
        /// Department objectives do carry weight, so they are averaged by it.
        /// Everything weightless counts equally rather than not at all.
        /// </summary>
        private static int CompanyObjectiveProgressFrom(IReadOnlyCollection<OkrObjective> objectives)
        {
            var totalWeight = objectives.Sum(o => o.Weight);

            return totalWeight > 0
                ? (int)Math.Round(objectives.Sum(o => (double)(o.Progress ?? 0) * o.Weight) / totalWeight)
                : (int)Math.Round(objectives.Average(o => (double)(o.Progress ?? 0)));
        }

        private static bool Counts(OkrObjective objective) => objective.StatusId != CancelledStatus;

        /// <summary>
        /// Everyone who took the key result on counts the same. Their objectives'
        /// weights are shares of their own quarter, not of this key result.
        /// </summary>
        private static int AssignedKeyResultProgressFrom(IReadOnlyCollection<OkrObjective> takers) =>
            (int)Math.Round(takers.Average(o => (double)(o.Progress ?? 0)));

        private async Task RecalculateCompanyObjectivesLinkedToAsync(int okrObjectiveId)
        {
            try
            {
                var links = await _linkDal.GetAllAsync(l => l.ObjectiveId == okrObjectiveId && l.IsActive);

                foreach (var companyObjectiveId in links.Select(l => l.CompanyObjectiveId).Distinct())
                {
                    await RecalculateForCompanyObjectiveAsync(companyObjectiveId);
                }
            }
            catch (Exception ex)
            {
                // The objective itself is already saved. A failure here leaves the
                // company figure stale rather than failing the caller's update.
                _logger.LogError(ex, "Rolling up objective {ObjectiveId} to its company objectives failed.", okrObjectiveId);
            }
        }

        private async Task RecalculateKeyResultsAssignedToAsync(int okrObjectiveId, HashSet<int> visited)
        {
            try
            {
                var keyResultIds = (await _assignmentDal.GetAllAsync(a => a.ObjectiveId == okrObjectiveId && a.IsActive))
                    .Where(a => a.KeyResultId is not null)
                    .Select(a => a.KeyResultId!.Value)
                    .Distinct();

                foreach (var keyResultId in keyResultIds)
                {
                    await RecalculateKeyResultAsync(keyResultId, visited);
                }
            }
            catch (Exception ex)
            {
                // Same as above: the taker's own update stands, the key result it
                // serves waits for the next write.
                _logger.LogError(ex, "Rolling up objective {ObjectiveId} to the key results it was assigned from failed.", okrObjectiveId);
            }
        }
    }
}
