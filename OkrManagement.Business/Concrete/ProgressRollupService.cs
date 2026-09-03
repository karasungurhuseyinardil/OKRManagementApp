using Microsoft.Extensions.Logging;
using OkrManagement.Business.Abstract;
using OkrManagement.DataAccess.Abstract;

namespace OkrManagement.Business.Concrete
{
    public class ProgressRollupService : IProgressRollupService
    {
        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly ICompanyObjectiveOkrObjectiveDal _linkDal;
        private readonly ILogger<ProgressRollupService> _logger;

        public ProgressRollupService(
            IKeyResultDal keyResultDal,
            IOkrObjectiveDal objectiveDal,
            ICompanyObjectiveDal companyObjectiveDal,
            ICompanyObjectiveOkrObjectiveDal linkDal,
            ILogger<ProgressRollupService> logger)
        {
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _companyObjectiveDal = companyObjectiveDal;
            _linkDal = linkDal;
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
                // Weighted by each key result's share. Every key result carries at
                // least 1, so the total is never zero and equal weights give the
                // plain average this used to compute.
                var totalWeight = keyResults.Sum(kr => Math.Max(kr.Weight, 1));

                var progress = (int)Math.Round(
                    keyResults.Sum(kr => (double)(kr.Progress ?? 0) * Math.Max(kr.Weight, 1)) / totalWeight);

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

            // Department objectives do carry weight, so they are averaged by it.
            // Everything weightless counts equally rather than not at all.
            var totalWeight = objectives.Sum(o => o.Weight);

            var progress = totalWeight > 0
                ? (int)Math.Round(
                    objectives.Sum(o => (double)(o.Progress ?? 0) * o.Weight) / totalWeight)
                : (int)Math.Round(objectives.Average(o => (double)(o.Progress ?? 0)));

            if (companyObjective.Progress != progress)
            {
                companyObjective.Progress = progress;
                companyObjective.UpdatedDate = DateTime.UtcNow;
                await _companyObjectiveDal.UpdateAsync(companyObjective);
            }
        }

        public async Task<bool> ObjectiveProgressIsDerivedAsync(int okrObjectiveId) =>
            (await _keyResultDal.GetAllAsync(kr => kr.OkrObjectiveId == okrObjectiveId && kr.IsActive)).Count > 0;

        public async Task<bool> CompanyObjectiveProgressIsDerivedAsync(int companyObjectiveId) =>
            (await _linkDal.GetAllAsync(l => l.CompanyObjectiveId == companyObjectiveId && l.IsActive)).Count > 0;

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
