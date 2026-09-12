using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Period;

namespace OkrManagement.Business.Concrete
{
    public class PeriodManager : IPeriodService
    {
        private readonly IPeriodDal _periodDal;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLog;
        private readonly ILogger<PeriodManager> _logger;

        public PeriodManager(IPeriodDal periodDal, IMapper mapper, IAuditLogService auditLog,
            ILogger<PeriodManager> logger)
        {
            _periodDal = periodDal;
            _mapper = mapper;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IDataResult<List<PeriodViewModel>>> GetAllPeriodsAsync()
        {
            try
            {
                var periods = await _periodDal.GetAllAsync(p => p.IsActive);

                var viewModels = _mapper.Map<List<PeriodViewModel>>(
                    periods.OrderByDescending(p => p.StartDate).ToList());

                return new SuccessDataResult<List<PeriodViewModel>>(viewModels, Messages.PeriodsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.GetAllPeriodsAsync failed.");
                return new ErrorDataResult<List<PeriodViewModel>>(Messages.PeriodsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<PeriodViewModel>> GetCurrentPeriodAsync()
        {
            try
            {
                var period = await _periodDal.GetCurrentAsync();
                if (period is null)
                {
                    return new ErrorDataResult<PeriodViewModel>(Messages.PeriodCurrentNotFound, (int)HttpStatusCode.NotFound);
                }

                return new SuccessDataResult<PeriodViewModel>(_mapper.Map<PeriodViewModel>(period), Messages.PeriodsListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.GetCurrentPeriodAsync failed.");
                return new ErrorDataResult<PeriodViewModel>(Messages.PeriodsFailedListed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> CreatePeriodAsync(AddPeriodViewModel periodViewModel)
        {
            if (periodViewModel.EndDate <= periodViewModel.StartDate)
            {
                return new ErrorResult(Messages.PeriodDatesInvalid, (int)HttpStatusCode.BadRequest);
            }

            var duplicate = await _periodDal.GetAsync(p => p.Name == periodViewModel.Name && p.IsActive);
            if (duplicate is not null)
            {
                return new ErrorResult(Messages.PeriodNameTaken, (int)HttpStatusCode.Conflict);
            }

            try
            {
                var period = _mapper.Map<Period>(periodViewModel);
                period.IsActive = true;

                await _periodDal.AddAsync(period);

                // Only one period is current; adding one that claims the flag takes
                // it from whichever period held it.
                if (period.IsCurrent)
                {
                    await _periodDal.ClearCurrentExceptAsync(period.Id);
                }

                return new SuccessResult(Messages.PeriodAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.CreatePeriodAsync failed.");
                return new ErrorResult(Messages.PeriodFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdatePeriodAsync(int id, UpdatePeriodViewModel periodViewModel)
        {
            try
            {
                var period = await _periodDal.GetAsync(p => p.Id == id);
                if (period is null)
                {
                    return new ErrorResult(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                var startDate = periodViewModel.StartDate ?? period.StartDate;
                var endDate = periodViewModel.EndDate ?? period.EndDate;

                if (endDate <= startDate)
                {
                    return new ErrorResult(Messages.PeriodDatesInvalid, (int)HttpStatusCode.BadRequest);
                }

                if (!string.IsNullOrWhiteSpace(periodViewModel.Name) && periodViewModel.Name != period.Name)
                {
                    var duplicate = await _periodDal.GetAsync(p => p.Name == periodViewModel.Name && p.IsActive);
                    if (duplicate is not null)
                    {
                        return new ErrorResult(Messages.PeriodNameTaken, (int)HttpStatusCode.Conflict);
                    }

                    period.Name = periodViewModel.Name;
                }

                period.StartDate = startDate;
                period.EndDate = endDate;

                await _periodDal.UpdateAsync(period);

                return new SuccessResult(Messages.PeriodUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.UpdatePeriodAsync failed.");
                return new ErrorResult(Messages.PeriodFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> SetCurrentPeriodAsync(int id)
        {
            try
            {
                var period = await _periodDal.GetAsync(p => p.Id == id && p.IsActive);
                if (period is null)
                {
                    return new ErrorResult(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                period.IsCurrent = true;

                // Making a closed cycle current reopens it: new objectives land
                // in the current one, and they cannot land somewhere sealed.
                period.IsClosed = false;

                await _periodDal.UpdateAsync(period);
                await _periodDal.ClearCurrentExceptAsync(period.Id);

                await _auditLog.RecordAsync(AuditAction.PeriodCurrentChanged, nameof(Period), id,
                    AuditMessages.SummaryPeriodCurrentChanged, [period.Name]);

                return new SuccessResult(Messages.PeriodCurrentChanged);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.SetCurrentPeriodAsync failed.");
                return new ErrorResult(Messages.PeriodFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> ClosePeriodAsync(int id)
        {
            try
            {
                var period = await _periodDal.GetAsync(p => p.Id == id && p.IsActive);
                if (period is null)
                {
                    return new ErrorResult(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                // Closing the cycle everything is being written into would stop the
                // application dead. Move the flag on first.
                if (period.IsCurrent)
                {
                    return new ErrorResult(Messages.PeriodCurrentNotClosable, (int)HttpStatusCode.BadRequest);
                }

                if (!period.IsClosed)
                {
                    period.IsClosed = true;
                    await _periodDal.UpdateAsync(period);

                    await _auditLog.RecordAsync(AuditAction.PeriodClosed, nameof(Period), id,
                        AuditMessages.SummaryPeriodClosed, [period.Name]);
                }

                return new SuccessResult(Messages.PeriodClosed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.ClosePeriodAsync failed for period {PeriodId}.", id);
                return new ErrorResult(Messages.PeriodFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> ReopenPeriodAsync(int id)
        {
            try
            {
                var period = await _periodDal.GetAsync(p => p.Id == id && p.IsActive);
                if (period is null)
                {
                    return new ErrorResult(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                if (period.IsClosed)
                {
                    period.IsClosed = false;
                    await _periodDal.UpdateAsync(period);

                    await _auditLog.RecordAsync(AuditAction.PeriodReopened, nameof(Period), id,
                        AuditMessages.SummaryPeriodReopened, [period.Name]);
                }

                return new SuccessResult(Messages.PeriodReopened);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.ReopenPeriodAsync failed for period {PeriodId}.", id);
                return new ErrorResult(Messages.PeriodFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<bool> IsPeriodClosedAsync(int? periodId)
        {
            if (periodId is not int id)
            {
                // An objective with no period predates them and belongs to no
                // cycle, so no cycle can have closed over it.
                return false;
            }

            return (await _periodDal.GetAsync(p => p.Id == id))?.IsClosed == true;
        }

        public async Task<IResult> DeletePeriodAsync(int id)
        {
            try
            {
                var period = await _periodDal.GetAsync(p => p.Id == id);
                if (period is null)
                {
                    return new ErrorResult(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                // Removing the period new objectives land in would leave the app with
                // nowhere to put them.
                if (period.IsCurrent)
                {
                    return new ErrorResult(Messages.PeriodCurrentNotDeletable, (int)HttpStatusCode.BadRequest);
                }

                await _periodDal.DeleteAsync(period);

                await _auditLog.RecordAsync(AuditAction.PeriodDeleted, nameof(Period), id,
                    AuditMessages.SummaryPeriodDeleted, [period.Name]);

                return new SuccessResult(Messages.PeriodDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PeriodManager.DeletePeriodAsync failed.");
                return new ErrorResult(Messages.PeriodFailedDeleted, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<int?> GetCurrentPeriodIdAsync() => (await _periodDal.GetCurrentAsync())?.Id;
    }
}
