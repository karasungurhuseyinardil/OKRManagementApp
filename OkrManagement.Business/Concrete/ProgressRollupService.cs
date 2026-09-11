using Microsoft.Extensions.Logging;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.Business.Concrete
{
    public class ProgressRollupService : IProgressRollupService
    {
        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly ICompanyObjectiveOkrObjectiveDal _linkDal;
        private readonly IPeriodDal _periodDal;
        private readonly ILogger<ProgressRollupService> _logger;

        public ProgressRollupService(
            IKeyResultDal keyResultDal,
            IOkrObjectiveDal objectiveDal,
            ICompanyObjectiveDal companyObjectiveDal,
            ICompanyObjectiveOkrObjectiveDal linkDal,
            IPeriodDal periodDal,
            ILogger<ProgressRollupService> logger)
        {
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _companyObjectiveDal = companyObjectiveDal;
            _linkDal = linkDal;
            _periodDal = periodDal;
            _logger = logger;
        }

        public async Task RecalculateForObjectiveAsync(int okrObjectiveId)
        {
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
        }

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
            var objectives = await _objectiveDal.GetAllAsync(o => objectiveIds.Contains(o.Id) && o.IsActive);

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

            var keyResultsByObjective = (await _keyResultDal.GetAllAsync(kr => kr.IsActive))
                .GroupBy(kr => kr.OkrObjectiveId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var objectives = await _objectiveDal.GetAllAsync(o => o.IsActive);
            var corrected = 0;

            foreach (var objective in objectives)
            {
                if (closedPeriodIds.Contains(objective.PeriodId) ||
                    !keyResultsByObjective.TryGetValue(objective.Id, out var keyResults))
                {
                    continue;
                }

                var progress = ObjectiveProgressFrom(keyResults);
                if (objective.Progress != progress)
                {
                    objective.Progress = progress;
                    objective.UpdatedDate = DateTime.UtcNow;
                    await _objectiveDal.UpdateAsync(objective);
                    corrected++;
                }
            }

            // Objectives first, so the company figures read the corrected ones.
            var objectivesById = objectives.ToDictionary(o => o.Id);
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

        public async Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId) =>
            (await _linkDal.GetAllAsync(l => l.CompanyObjectiveId == companyObjectiveId && l.IsActive)).Count > 0;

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
    }
}
