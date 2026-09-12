using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Business.Concrete
{
    public class CompanyObjectiveManager : ICompanyObjectiveService
    {
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly ICompanyObjectiveOkrObjectiveDal _linkDal;
        private readonly IMapper _mapper;
        private readonly IPeriodService _periodService;
        private readonly IProgressRollupService _progressRollup;
        private readonly IAuditLogService _auditLog;
        private readonly ILogger<CompanyObjectiveManager> _logger;

        public CompanyObjectiveManager(ICompanyObjectiveDal companyObjectiveDal,
            ICompanyObjectiveOkrObjectiveDal linkDal, IMapper mapper,
            IPeriodService periodService, IProgressRollupService progressRollup,
            IAuditLogService auditLog, ILogger<CompanyObjectiveManager> logger)
        {
            _companyObjectiveDal = companyObjectiveDal;
            _linkDal = linkDal;
            _mapper = mapper;
            _periodService = periodService;
            _progressRollup = progressRollup;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IResult> CreateCompanyObjectiveAsync(AddCompanyObjectiveViewModel companyObjectiveViewModel)
        {
            var companyObjective = _mapper.Map<CompanyObjective>(companyObjectiveViewModel);
            companyObjective.Progress = 0;
            companyObjective.CreatedDate = DateTime.UtcNow;
            companyObjective.UpdatedDate = DateTime.UtcNow;
            companyObjective.IsActive = true;
            companyObjective.PeriodId = companyObjectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();

            if (await _periodService.IsPeriodClosedAsync(companyObjective.PeriodId))
            {
                return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                await _companyObjectiveDal.AddAsync(companyObjective);
                return new SuccessResult(Messages.CompanyObjectiveSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.CreateCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<CompanyObjectiveCarryOverResultViewModel>> CarryOverAsync(CarryOverObjectivesViewModel model)
        {
            if (model.FromPeriodId == model.ToPeriodId)
            {
                return new ErrorDataResult<CompanyObjectiveCarryOverResultViewModel>(
                    Messages.CarryOverSamePeriod, (int)HttpStatusCode.BadRequest);
            }

            var periods = await _periodService.GetAllPeriodsAsync();
            var targetPeriod = periods.Data?.FirstOrDefault(p => p.Id == model.ToPeriodId);

            if (targetPeriod is null || periods.Data?.Any(p => p.Id == model.FromPeriodId) != true)
            {
                return new ErrorDataResult<CompanyObjectiveCarryOverResultViewModel>(
                    Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            if (targetPeriod.IsClosed)
            {
                return new ErrorDataResult<CompanyObjectiveCarryOverResultViewModel>(
                    Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                var source = await _companyObjectiveDal.GetAllAsync(co =>
                    co.IsActive && co.PeriodId == model.FromPeriodId);

                var titlesInTarget = (await _companyObjectiveDal.GetAllAsync(co =>
                        co.IsActive && co.PeriodId == model.ToPeriodId))
                    .Select(co => co.Title)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var toCarry = source
                    .Where(co => (co.Progress ?? 0) < 100 && !titlesInTarget.Contains(co.Title))
                    .ToList();

                var result = new CompanyObjectiveCarryOverResultViewModel
                {
                    SkippedCount = source.Count - toCarry.Count
                };

                foreach (var companyObjective in toCarry)
                {
                    await _companyObjectiveDal.AddAsync(new Entity.Concrete.CompanyObjective
                    {
                        Title = companyObjective.Title,
                        Weight = companyObjective.Weight,
                        Progress = 0,
                        StatusId = (int)OkrStatus.DevamEdiyor,
                        PeriodId = model.ToPeriodId,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow,
                        IsActive = true
                    });

                    result.CopiedCount++;
                }

                if (result.CopiedCount > 0)
                {
                    await _auditLog.RecordAsync(AuditAction.ObjectivesCarriedOver,
                        nameof(Entity.Concrete.CompanyObjective), model.ToPeriodId,
                        AuditMessages.SummaryCompanyObjectivesCarriedOver,
                        [result.CopiedCount, targetPeriod.Name]);
                }

                return new SuccessDataResult<CompanyObjectiveCarryOverResultViewModel>(
                    result, Messages.ObjectivesCarriedOver);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.CarryOverAsync failed.");
                return new ErrorDataResult<CompanyObjectiveCarryOverResultViewModel>(
                    Messages.ObjectivesCarryOverFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeleteCompanyObjectiveAsync(int id)
        {
            try
            {
                var existingObjective = await _companyObjectiveDal.GetAsync(co => co.Id == id);

                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                if (await _periodService.IsPeriodClosedAsync(existingObjective.PeriodId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                await _companyObjectiveDal.DeleteAsync(existingObjective);

                // Its department objectives no longer count towards anything. With
                // the links closed they show as unlinked and can be attached
                // elsewhere, rather than pointing at an objective nobody can see.
                foreach (var link in await _linkDal.GetAllAsync(l => l.CompanyObjectiveId == id && l.IsActive))
                {
                    await _linkDal.DeleteAsync(link);
                }

                await _auditLog.RecordAsync(AuditAction.CompanyObjectiveDeleted, nameof(CompanyObjective), id,
                    AuditMessages.SummaryCompanyObjectiveDeleted, [existingObjective.Title]);

                return new SuccessResult(Messages.CompanyObjectiveSuccessDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.DeleteCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedDeleted, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<List<CompanyObjectiveViewModel>>> GetAllCompanyObjectivesAsync(int? periodId = null)
        {
            try
            {
                var companyObjectives = await _companyObjectiveDal
                    .GetAllAsync(co => co.IsActive && (periodId == null || co.PeriodId == periodId));
                var companyObjectiveViewModels = _mapper.Map<List<CompanyObjectiveViewModel>>(companyObjectives);

                var totalWeight = companyObjectives.Sum(co => co.Weight);

                // One query for the whole page: which of these have a department
                // objective under them that counts, and therefore a computed
                // progress. The rollup owns the rule, so a cancelled one is left
                // out here exactly as it is from the figure.
                var derivedIds = await _progressRollup.CompanyObjectivesWithDerivedProgressAsync(
                    companyObjectives.Select(co => co.Id).ToList());

                foreach (var objective in companyObjectiveViewModels)
                {
                    objective.TotalWeight = totalWeight;
                    objective.IsProgressDerived = derivedIds.Contains(objective.Id);
                }

                return new SuccessDataResult<List<CompanyObjectiveViewModel>>(companyObjectiveViewModels, Messages.CompanyObjectivesListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.GetAllCompanyObjectivesAsync failed.");
                return new ErrorDataResult<List<CompanyObjectiveViewModel>>(Messages.CompanyObjectivesFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<CompanyObjectiveDetailViewModel>> GetCompanyObjectiveWithOkrObjectivesAsync(int companyObjectiveId)
        {
            var companyObjectives = await _companyObjectiveDal.GetCompanyObjectiveWithOkrObjectivesAsync(companyObjectiveId);
            if (companyObjectives == null)
            {
                return new ErrorDataResult<CompanyObjectiveDetailViewModel>(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }
            var companyObjectivesViewModel = _mapper.Map<CompanyObjectiveDetailViewModel>(companyObjectives);
            return new SuccessDataResult<CompanyObjectiveDetailViewModel>(companyObjectivesViewModel, Messages.CompanyObjectivesListed);
        }

        public async Task<IResult> UpdateCompanyObjectiveAsync(UpdateCompanyObjectiveViewModel companyObjectiveViewModel, int id)
        {
            try
            {
                var existingObjective = await _companyObjectiveDal.GetAsync(co => co.Id == id);
                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                if (await _periodService.IsPeriodClosedAsync(existingObjective.PeriodId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                // Sadece gönderilen alanları güncelle
                if (!string.IsNullOrEmpty(companyObjectiveViewModel.Title))
                {
                    existingObjective.Title = companyObjectiveViewModel.Title;
                }
                if (companyObjectiveViewModel.Weight.HasValue)
                {
                    existingObjective.Weight = companyObjectiveViewModel.Weight.Value;
                }
                // Derived from the department objectives linked to it, when there
                // are any; entered by hand only while it stands alone.
                if (companyObjectiveViewModel.Progress.HasValue &&
                    !await _progressRollup.CompanyObjectiveProgressIsDerivedAsync(id))
                {
                    existingObjective.Progress = companyObjectiveViewModel.Progress.Value;
                }
                existingObjective.UpdatedDate = DateTime.UtcNow;

                await _companyObjectiveDal.UpdateAsync(existingObjective);
                return new SuccessResult(Messages.CompanyObjectiveSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CompanyObjectiveManager.UpdateCompanyObjectiveAsync failed.");
                return new ErrorResult(Messages.CompanyObjectiveFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}