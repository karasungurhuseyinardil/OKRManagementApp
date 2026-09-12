using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Business.Extensions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.Core.Abstractions;
using System.Security.Claims;

namespace OkrManagement.Business.Concrete
{
    public class KeyResultManager : IKeyResultService
    {
        private readonly IKeyResultDal _keyResultDal;
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly IPeriodService _periodService;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUser;
        private readonly IProgressRollupService _progressRollup;
        private readonly IAuditLogService _auditLog;
        private readonly IKeyResultOkrObjectiveDal _assignmentDal;
        private readonly IOkrObjectiveUserDal _objectiveUserDal;
        private readonly ILogger<KeyResultManager> _logger;

        public KeyResultManager(IKeyResultDal keyResultDal, IOkrObjectiveDal objectiveDal,
            IPeriodService periodService, IMapper mapper, ICurrentUserService currentUser,
            IProgressRollupService progressRollup, IAuditLogService auditLog,
            IKeyResultOkrObjectiveDal assignmentDal, IOkrObjectiveUserDal objectiveUserDal,
            ILogger<KeyResultManager> logger)
        {
            _assignmentDal = assignmentDal;
            _objectiveUserDal = objectiveUserDal;
            _keyResultDal = keyResultDal;
            _objectiveDal = objectiveDal;
            _periodService = periodService;
            _mapper = mapper;
            _currentUser = currentUser;
            _progressRollup = progressRollup;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IDataResult<int>> CreateKeyResultAsync(AddKeyResultViewModel keyResultViewModel)
        {
            // Force CreatedByUserId to be the current user from the token
            var currentUserId = _currentUser.UserId;
            if (currentUserId > 0)
            {
                keyResultViewModel.CreatedByUserId = currentUserId;
            }

            var objective = await _objectiveDal.GetAsync(o => o.Id == keyResultViewModel.OkrObjectiveId && o.IsActive);
            if (objective is null)
            {
                return new ErrorDataResult<int>(default, Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            // A new key result moves the objective's number, so adding one takes
            // what editing the objective takes: owning it, or TeamOKRs.Edit.
            var owners = await _objectiveUserDal.GetAllAsync(ou => ou.OkrObjectiveId == objective.Id && ou.IsActive);
            var callerOwnsIt = owners.Any(ou => ou.UserId == currentUserId);

            if (!callerOwnsIt && !_currentUser.CanEditOthersOkrs())
            {
                return new ErrorDataResult<int>(default, Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            var keyResult = _mapper.Map<KeyResult>(keyResultViewModel);

            // It belongs with the objective's owner, who reports on it, even when
            // a manager wrote it for them.
            keyResult.OwnerId = callerOwnsIt
                ? currentUserId
                : owners.FirstOrDefault()?.UserId ?? keyResultViewModel.CreatedByUserId;
            keyResult.Weight = keyResultViewModel.Weight ?? 1;

            if (await _periodService.IsObjectiveInClosedPeriodAsync(_objectiveDal, keyResult.OkrObjectiveId))
            {
                return new ErrorDataResult<int>(default, Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }
            keyResult.Progress = 0;
            keyResult.CreatedDate = DateTime.UtcNow;
            keyResult.UpdatedDate = DateTime.UtcNow;
            keyResult.IsActive = true;

            try
            {
                await _keyResultDal.AddAsync(keyResult);

                // A new key result starts at zero and drags the objective average
                // down, so the objective has to be recomputed.
                await _progressRollup.RecalculateForObjectiveAsync(keyResult.OkrObjectiveId);

                return new SuccessDataResult<int>(keyResult.Id, Messages.KeyResultSuccessAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.CreateKeyResultAsync failed.");
                return new ErrorDataResult<int>(default, Messages.KeyResultFailedAdded, (int)HttpStatusCode.InternalServerError);
            }
        }


        public async Task<IResult> DeleteKeyResultAsync(int id)
        {
            try
            {
                var existingKeyResult = await _keyResultDal.GetAsync(kr => kr.Id == id);

                if (existingKeyResult == null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                 // Check ownership
                var currentUserId = _currentUser.UserId;
                
                if (existingKeyResult.OwnerId != currentUserId && !_currentUser.CanDeleteOthersOkrs())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (await _periodService.IsObjectiveInClosedPeriodAsync(_objectiveDal, existingKeyResult.OkrObjectiveId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                await _keyResultDal.DeleteAsync(existingKeyResult);

                // The people who took it on keep their objectives; those just stop
                // feeding a key result that is gone.
                foreach (var assignment in await _assignmentDal.GetAllAsync(a => a.KeyResultId == id && a.IsActive))
                {
                    await _assignmentDal.DeleteAsync(assignment);
                }

                await _progressRollup.RecalculateForObjectiveAsync(existingKeyResult.OkrObjectiveId);

                await _auditLog.RecordAsync(AuditAction.KeyResultDeleted, nameof(KeyResult), id,
                    AuditMessages.SummaryKeyResultDeleted, [existingKeyResult.Title]);

                return new SuccessResult(Messages.KeyResultSuccessDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.DeleteKeyResultAsync failed.");
                return new ErrorResult(Messages.KeyResultFailedDeleted, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateKeyResultAsync(UpdateKeyResultViewModel keyResultViewModel, int id)
        {
            try
            {
                var existingKeyResult = await _keyResultDal.GetAsync(kr => kr.Id == id);

                if (existingKeyResult == null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check ownership
                var currentUserId = _currentUser.UserId;
                
                if (existingKeyResult.OwnerId != currentUserId && !_currentUser.CanEditOthersOkrs())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (await _periodService.IsObjectiveInClosedPeriodAsync(_objectiveDal, existingKeyResult.OkrObjectiveId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                // Partial update: a progress change does not resend the title.
                if (keyResultViewModel.Title is not null)
                {
                    existingKeyResult.Title = keyResultViewModel.Title;
                }
                if (keyResultViewModel.TargetDate.HasValue)
                {
                    existingKeyResult.TargetDate = keyResultViewModel.TargetDate.Value;
                }
                // Once assigned, progress comes from the people who took it on; a
                // value sent here would only be overwritten by their next update.
                if (keyResultViewModel.Progress.HasValue &&
                    !await _progressRollup.KeyResultProgressIsDerivedAsync(id))
                {
                    existingKeyResult.Progress = keyResultViewModel.Progress.Value;
                }
                if (keyResultViewModel.Weight.HasValue)
                {
                    existingKeyResult.Weight = keyResultViewModel.Weight.Value;
                }
                existingKeyResult.UpdatedDate = DateTime.UtcNow;

                await _keyResultDal.UpdateAsync(existingKeyResult);

                // Weight changes the objective's number just as progress does.
                if (keyResultViewModel.Progress.HasValue || keyResultViewModel.Weight.HasValue)
                {
                    await _progressRollup.RecalculateForObjectiveAsync(existingKeyResult.OkrObjectiveId);
                }

                return new SuccessResult(Messages.KeyResultSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.UpdateKeyResultAsync failed.");
                return new ErrorResult(Messages.KeyResultFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }
    }
}