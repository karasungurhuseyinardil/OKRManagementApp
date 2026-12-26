using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Measures;
using OkrManagement.Business.Extensions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.KeyResult;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Localization;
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
        private readonly IKeyResultTransactionDal _historyDal;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMessageLocalizer _localizer;
        private readonly ITeamAccessService _teamAccess;

        public KeyResultManager(IKeyResultDal keyResultDal, IOkrObjectiveDal objectiveDal,
            IPeriodService periodService, IMapper mapper, ICurrentUserService currentUser,
            IProgressRollupService progressRollup, IAuditLogService auditLog,
            IKeyResultOkrObjectiveDal assignmentDal, IOkrObjectiveUserDal objectiveUserDal,
            ILogger<KeyResultManager> logger, IKeyResultTransactionDal historyDal,
            IUnitOfWork unitOfWork, IMessageLocalizer localizer, ITeamAccessService teamAccess)
        {
            _teamAccess = teamAccess;
            _historyDal = historyDal;
            _unitOfWork = unitOfWork;
            _localizer = localizer;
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
            // what editing the objective takes: owning it, or leading its owner.
            var owners = await _objectiveUserDal.GetAllAsync(ou => ou.OkrObjectiveId == objective.Id && ou.IsActive);
            var callerOwnsIt = owners.Any(ou => ou.UserId == currentUserId);

            if (!await _teamAccess.CanEditOkrsOfAsync(owners.Select(ou => ou.UserId).OfType<int>().ToList()))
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
            if (keyResult.TargetValue.HasValue)
            {
                keyResult.StartValue ??= 0;
                keyResult.CurrentValue = keyResult.StartValue;
                keyResult.Unit = UnitOrNull(keyResult.Unit);
            }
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

                if (!await _teamAccess.CanDeleteOkrsOfAsync(existingKeyResult.OwnerId))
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
                if (existingKeyResult is null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                if (await WhyNotEditableAsync(existingKeyResult) is { } refusal)
                {
                    return refusal;
                }

                var progressIsDerived = await _progressRollup.KeyResultProgressIsDerivedAsync(id);
                var progressBefore = existingKeyResult.Progress ?? 0;

                if (WhyMeasureIsRefused(existingKeyResult, keyResultViewModel) is { } measureRefusal)
                {
                    return measureRefusal;
                }

                var measureChanged = ApplyMeasure(existingKeyResult, keyResultViewModel, progressIsDerived);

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
                if (keyResultViewModel.Progress.HasValue && !progressIsDerived)
                {
                    existingKeyResult.Progress = keyResultViewModel.Progress.Value;
                }
                if (keyResultViewModel.Weight.HasValue)
                {
                    existingKeyResult.Weight = keyResultViewModel.Weight.Value;
                }
                existingKeyResult.UpdatedDate = DateTime.UtcNow;

                var progressAfter = existingKeyResult.Progress ?? 0;

                await _unitOfWork.BeginTransactionAsync();

                await _keyResultDal.UpdateAsync(existingKeyResult);

                // Moving the goalposts moves the progress too, and the history
                // should say why it jumped.
                if (measureChanged && progressAfter != progressBefore)
                {
                    await _historyDal.AddAsync(new KeyResultTransaction
                    {
                        KeyResultId = id,
                        Content = _localizer.Render(Messages.KeyResultMeasureChanged, [progressBefore, progressAfter]),
                        StartingRate = progressBefore,
                        EndingRate = progressAfter,
                        Value = existingKeyResult.CurrentValue,
                        UpdatedByUserId = _currentUser.UserId
                    });
                }

                // Weight changes the objective's number just as progress does.
                if (keyResultViewModel.Progress.HasValue || keyResultViewModel.Weight.HasValue || measureChanged)
                {
                    await _progressRollup.RecalculateForObjectiveAsync(existingKeyResult.OkrObjectiveId);
                }

                await _unitOfWork.CommitTransactionAsync();

                return new SuccessResult(Messages.KeyResultSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.UpdateKeyResultAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.KeyResultFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> CheckInAsync(int id, KeyResultCheckInViewModel checkIn)
        {
            try
            {
                var keyResult = await _keyResultDal.GetAsync(kr => kr.Id == id);
                if (keyResult is null)
                {
                    return new ErrorResult(Messages.KeyResultNotFound, (int)HttpStatusCode.NotFound);
                }

                if (await WhyNotEditableAsync(keyResult) is { } refusal)
                {
                    return refusal;
                }

                if (await _progressRollup.KeyResultProgressIsDerivedAsync(id))
                {
                    return new ErrorResult(Messages.KeyResultProgressDerived, (int)HttpStatusCode.BadRequest);
                }

                var isMeasured = keyResult.TargetValue.HasValue;
                if (isMeasured && checkIn.Value is null)
                {
                    return new ErrorResult(Messages.KeyResultNeedsValue, (int)HttpStatusCode.BadRequest);
                }
                if (!isMeasured && checkIn.Progress is null)
                {
                    return new ErrorResult(Messages.KeyResultNotMeasured, (int)HttpStatusCode.BadRequest);
                }

                var from = keyResult.Progress ?? 0;
                var to = isMeasured
                    ? KeyResultMeasure.ProgressOf(keyResult.StartValue ?? 0, keyResult.TargetValue!.Value, checkIn.Value!.Value)
                    : checkIn.Progress!.Value;
                var note = string.IsNullOrWhiteSpace(checkIn.Note)
                    ? _localizer.Render(Messages.KeyResultProgressMoved, [from, to])
                    : checkIn.Note.Trim();

                await _unitOfWork.BeginTransactionAsync();

                keyResult.Progress = to;
                if (isMeasured)
                {
                    keyResult.CurrentValue = checkIn.Value;
                }
                keyResult.UpdatedDate = DateTime.UtcNow;
                await _keyResultDal.UpdateAsync(keyResult);

                await _historyDal.AddAsync(new KeyResultTransaction
                {
                    KeyResultId = id,
                    Content = note,
                    StartingRate = from,
                    EndingRate = to,
                    Value = isMeasured ? checkIn.Value : null,
                    UpdatedByUserId = _currentUser.UserId
                });

                await _progressRollup.RecalculateForObjectiveAsync(keyResult.OkrObjectiveId);

                await _unitOfWork.CommitTransactionAsync();

                return new SuccessResult(Messages.KeyResultSuccessUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyResultManager.CheckInAsync failed for key result {KeyResultId}.", id);
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.KeyResultFailedUpdated, (int)HttpStatusCode.InternalServerError);
            }
        }

        private static bool TouchesMeasure(UpdateKeyResultViewModel update) =>
            update.StartValue.HasValue || update.TargetValue.HasValue || update.Unit is not null;

        /// <summary>What is wrong with the measure the update would leave behind; null when nothing is.</summary>
        private static IResult? WhyMeasureIsRefused(KeyResult keyResult, UpdateKeyResultViewModel update)
        {
            var staysMeasured = update.IsMeasured != false && (keyResult.TargetValue ?? update.TargetValue).HasValue;

            // A percentage sent for a measured key result would contradict its value.
            if (staysMeasured && update.Progress.HasValue)
            {
                return new ErrorResult(Messages.KeyResultNeedsValue, (int)HttpStatusCode.BadRequest);
            }

            if (update.IsMeasured == false)
            {
                return null;
            }

            if (!staysMeasured)
            {
                return TouchesMeasure(update) || update.IsMeasured == true
                    ? new ErrorResult(ValidationMessages.MeasureTargetRequired, (int)HttpStatusCode.BadRequest)
                    : null;
            }

            var target = update.TargetValue ?? keyResult.TargetValue;
            var start = update.StartValue ?? keyResult.StartValue ?? 0;

            return target == start
                ? new ErrorResult(ValidationMessages.MeasureTargetEqualsStart, (int)HttpStatusCode.BadRequest)
                : null;
        }

        /// <summary>
        /// Writes the measure the update asks for and brings progress in line with
        /// it. Returns whether anything about the measure was changed.
        /// </summary>
        private static bool ApplyMeasure(KeyResult keyResult, UpdateKeyResultViewModel update, bool progressIsDerived)
        {
            if (update.IsMeasured == false)
            {
                var wasMeasured = keyResult.TargetValue.HasValue;
                keyResult.StartValue = null;
                keyResult.TargetValue = null;
                keyResult.CurrentValue = null;
                keyResult.Unit = null;
                return wasMeasured;
            }

            if (!TouchesMeasure(update))
            {
                return false;
            }

            var start = update.StartValue ?? keyResult.StartValue ?? 0;
            var target = (update.TargetValue ?? keyResult.TargetValue)!.Value;

            // One that was a percentage until now keeps its progress: the value
            // is read back from it.
            keyResult.CurrentValue ??= KeyResultMeasure.ValueAt(start, target, keyResult.Progress ?? 0);
            keyResult.StartValue = start;
            keyResult.TargetValue = target;
            keyResult.Unit = update.Unit is null ? keyResult.Unit : UnitOrNull(update.Unit);

            if (!progressIsDerived)
            {
                keyResult.Progress = KeyResultMeasure.ProgressOf(start, target, keyResult.CurrentValue.Value);
            }

            return true;
        }

        private static string? UnitOrNull(string? unit) => string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();

        /// <summary>
        /// Null when the caller may change this key result; otherwise what to tell
        /// them. Owning it is enough, and so is leading its owner with TeamOKRs.Edit.
        /// </summary>
        private async Task<IResult?> WhyNotEditableAsync(KeyResult keyResult)
        {
            if (!await _teamAccess.CanEditOkrsOfAsync(keyResult.OwnerId))
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            return await _periodService.IsObjectiveInClosedPeriodAsync(_objectiveDal, keyResult.OkrObjectiveId)
                ? new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest)
                : null;
        }
    }
}