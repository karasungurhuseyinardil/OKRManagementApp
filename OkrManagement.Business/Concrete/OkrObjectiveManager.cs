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
using OkrManagement.ViewModel.Objective;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Business.Concrete
{
    public class OkrObjectiveManager : IOkrObjectiveService
    {
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly IMapper _mapper;
        private readonly ICompanyObjectiveOkrObjectiveDal _companyObjective_OkrObjectiveDal;
        private readonly ICompanyObjectiveDal _companyObjectiveDal;
        private readonly IDepartmentService _departmentService;
        private readonly IOkrObjectiveUserDal _okrObjectiveUserDal;
        private readonly IKeyResultDal _keyResultDal;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPeriodService _periodService;
        private readonly IProgressRollupService _progressRollup;
        private readonly IAuditLogService _auditLog;
        private readonly IKeyResultOkrObjectiveDal _assignmentDal;
        private readonly ILogger<OkrObjectiveManager> _logger;
        private readonly IUserDal _userDal;
        private readonly ITeamAccessService _teamAccess;

        public OkrObjectiveManager(IOkrObjectiveDal objectiveDal, IMapper mapper, ICompanyObjectiveOkrObjectiveDal companyObjective_OkrObjectiveDal, ICompanyObjectiveDal companyObjectiveDal, IDepartmentService departmentService, IOkrObjectiveUserDal okrObjectiveUserDal, IKeyResultDal keyResultDal, IUnitOfWork unitOfWork, ICurrentUserService currentUser,
            IPeriodService periodService, IProgressRollupService progressRollup,
            IAuditLogService auditLog, IKeyResultOkrObjectiveDal assignmentDal, ILogger<OkrObjectiveManager> logger, IUserDal userDal,
            ITeamAccessService teamAccess)
        {
            _teamAccess = teamAccess;
            _userDal = userDal;
            _assignmentDal = assignmentDal;
            _objectiveDal = objectiveDal;
            _mapper = mapper;
            _companyObjective_OkrObjectiveDal = companyObjective_OkrObjectiveDal;
            _companyObjectiveDal = companyObjectiveDal;
            _departmentService = departmentService;
            _okrObjectiveUserDal = okrObjectiveUserDal;
            _keyResultDal = keyResultDal;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _periodService = periodService;
            _progressRollup = progressRollup;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IResult> CreateDepartmanObjectiveAsync(AddDepartmentOkrObjectiveViewModel objectiveViewModel)
        {
            // The owner is whoever holds the token. Without this, any department
            // manager could file an objective under a different manager's name.
            var currentUserId = _currentUser.UserId;
            if (currentUserId > 0)
            {
                objectiveViewModel.CreatedByUserId = currentUserId;
            }

            var isDepartmentManager = await _departmentService.IsUserDepartmentManagerAsync(objectiveViewModel.CreatedByUserId);
            if (!isDepartmentManager)
            {
                return new ErrorResult(Messages.ObjectiveAddedRole, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var objective = _mapper.Map<OkrObjective>(objectiveViewModel);
                objective.CompanyId = await CallerCompanyIdAsync();
                objective.Progress = 0;
                objective.CreatedDate = DateTime.UtcNow;
                objective.UpdatedDate = DateTime.UtcNow;
                objective.IsActive = true;
                objective.PeriodId = objectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();

                if (await _periodService.IsPeriodClosedAsync(objective.PeriodId))
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                var linkError = await CheckCompanyObjectiveLinkAsync(objectiveViewModel.CompanyObjectiveId, objective.PeriodId);
                if (linkError is not null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return linkError;
                }

                await _objectiveDal.AddAsync(objective);

                // Oluşturulan departman hedefinin hangi şirket hedefine bağlı olduğunu eklemek için
                var companyObjectiveOkrObjective = new CompanyObjectiveOkrObjective
                {
                    CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId,
                    ObjectiveId = objective.Id
                };
                companyObjectiveOkrObjective.IsActive = true;
                await _companyObjective_OkrObjectiveDal.AddAsync(companyObjectiveOkrObjective);

                // Oluşturulan departman hedefinin kime ait olduğunu eklemek için
                var objectiveUser = new OkrObjectiveUser
                {
                    UserId = objectiveViewModel.CreatedByUserId,
                    OkrObjectiveId = objective.Id
                };
                objectiveUser.IsActive = true;
                await _okrObjectiveUserDal.AddAsync(objectiveUser);

                await _unitOfWork.CommitTransactionAsync();

                // A new objective carries weight at zero progress, so the company
                // objective it joins now reads lower.
                await _progressRollup.RecalculateForObjectiveAsync(objective.Id);

                return new SuccessResult(Messages.ObjectiveAddedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.CreateDepartmanObjectiveAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.ObjectiveAddedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> CreateObjectiveAsync(AddOkrObjectiveViewModel objectiveViewModel)
        {
            try
            {
                // Force CreatedByUserId to be the current user from the token
                var currentUserId = _currentUser.UserId;
                if (currentUserId > 0)
                {
                    objectiveViewModel.CreatedByUserId = currentUserId;
                }

                var objective = _mapper.Map<OkrObjective>(objectiveViewModel);
                objective.CompanyId = await CallerCompanyIdAsync();
                objective.Progress = 0;
                objective.CreatedDate = DateTime.UtcNow;
                objective.UpdatedDate = DateTime.UtcNow;
                objective.IsActive = true;
                objective.PeriodId = objectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();

                if (await _periodService.IsPeriodClosedAsync(objective.PeriodId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                await _unitOfWork.BeginTransactionAsync();

                await _objectiveDal.AddAsync(objective);

                var objectiveUser = new OkrObjectiveUser
                {
                    UserId = objectiveViewModel.CreatedByUserId,
                    OkrObjectiveId = objective.Id
                };
                objectiveUser.IsActive = true;
                await _okrObjectiveUserDal.AddAsync(objectiveUser);

                await _unitOfWork.CommitTransactionAsync();

                return new SuccessResult(Messages.ObjectiveAddedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.CreateObjectiveAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.ObjectiveAddedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeleteObjectiveAsync(int id)
        {
            try
            {
                var existingObjective = await _objectiveDal.GetAsync(o => o.Id == id);

                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                if (!await _teamAccess.CanDeleteOkrsOfAsync(await OwnerIdsAsync(id)))
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (await _periodService.IsPeriodClosedAsync(existingObjective.PeriodId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                var links = await _companyObjective_OkrObjectiveDal.GetAllAsync(l => l.ObjectiveId == id && l.IsActive);
                var keyResults = await _keyResultDal.GetAllAsync(kr => kr.OkrObjectiveId == id && kr.IsActive);
                var keyResultIds = keyResults.Select(kr => kr.Id).ToList();

                // Two kinds: what this objective fed, having been taken on from
                // someone's key result, and what others took on from its key results.
                var assignments = await _assignmentDal.GetAllAsync(a => a.IsActive &&
                    (a.ObjectiveId == id || (a.KeyResultId != null && keyResultIds.Contains(a.KeyResultId.Value))));

                await _unitOfWork.BeginTransactionAsync();

                await _objectiveDal.DeleteAsync(existingObjective);

                // Its key results go with it: left active, they would still be
                // announced as due although nobody can open them any more.
                foreach (var keyResult in keyResults)
                {
                    await _keyResultDal.DeleteAsync(keyResult);
                }

                // A deleted objective stops counting towards its company objective:
                // the link closes and the figure is worked out without it. Left open,
                // the company objective would read as derived from nothing.
                foreach (var link in links)
                {
                    await _companyObjective_OkrObjectiveDal.DeleteAsync(link);
                }

                // The people who took a key result on keep their objectives; those
                // just stop feeding something that is gone.
                foreach (var assignment in assignments)
                {
                    await _assignmentDal.DeleteAsync(assignment);
                }

                await _unitOfWork.CommitTransactionAsync();

                // From here on the delete stands; a figure that cannot be worked out
                // now waits for its next write.
                foreach (var companyObjectiveId in links.Select(l => l.CompanyObjectiveId).Distinct())
                {
                    try
                    {
                        await _progressRollup.RecalculateForCompanyObjectiveAsync(companyObjectiveId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Rolling up company objective {CompanyObjectiveId} after a delete failed.", companyObjectiveId);
                    }
                }

                // If this was the last objective feeding a key result, the key result
                // keeps its value and is tracked by hand again.
                foreach (var keyResultId in assignments
                    .Where(a => a.ObjectiveId == id && a.KeyResultId is not null)
                    .Select(a => a.KeyResultId!.Value)
                    .Distinct())
                {
                    try
                    {
                        await _progressRollup.RecalculateForKeyResultAsync(keyResultId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Rolling up key result {KeyResultId} after a delete failed.", keyResultId);
                    }
                }

                await _auditLog.RecordAsync(AuditAction.ObjectiveDeleted, nameof(OkrObjective), id,
                    AuditMessages.SummaryObjectiveDeleted, [existingObjective.Title]);

                return new SuccessResult(Messages.ObjectiveDeletedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.DeleteObjectiveAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.ObjectiveDeletedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<CarryOverResultViewModel>> CarryOverObjectivesAsync(CarryOverObjectivesViewModel model)
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
            {
                return new ErrorDataResult<CarryOverResultViewModel>(Messages.NotAuthorized, (int)HttpStatusCode.Unauthorized);
            }

            if (model.FromPeriodId == model.ToPeriodId)
            {
                return new ErrorDataResult<CarryOverResultViewModel>(Messages.CarryOverSamePeriod, (int)HttpStatusCode.BadRequest);
            }

            var periods = await _periodService.GetAllPeriodsAsync();
            var targetPeriod = periods.Data?.FirstOrDefault(p => p.Id == model.ToPeriodId);

            if (targetPeriod is null || periods.Data?.Any(p => p.Id == model.FromPeriodId) != true)
            {
                return new ErrorDataResult<CarryOverResultViewModel>(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
            }

            // Copying out of a closed cycle is the whole point; copying into one
            // is writing to it.
            if (targetPeriod.IsClosed)
            {
                return new ErrorDataResult<CarryOverResultViewModel>(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
            }

            try
            {
                // Only the caller's own objectives: carrying someone else's work
                // into a new quarter is not a decision this endpoint makes.
                var ownedIds = (await _okrObjectiveUserDal.GetAllAsync(ou => ou.UserId == userId && ou.IsActive))
                    .Select(ou => ou.OkrObjectiveId)
                    .ToList();

                var sourceObjectives = await _objectiveDal.GetAllAsync(o =>
                    ownedIds.Contains(o.Id) && o.IsActive && o.PeriodId == model.FromPeriodId);

                // A finished objective has nowhere to go - at 100%, or marked
                // completed short of it - and neither has one given up on. One
                // carried by an earlier run is already there. Titles identify it:
                // the copy is a new row and shares nothing else with its source.
                var titlesInTarget = (await _objectiveDal.GetAllAsync(o =>
                        ownedIds.Contains(o.Id) && o.IsActive && o.PeriodId == model.ToPeriodId))
                    .Select(o => o.Title)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var toCarry = sourceObjectives
                    .Where(o => (o.Progress ?? 0) < 100 &&
                                o.StatusId != (int)OkrStatus.Tamamlandi &&
                                o.StatusId != (int)OkrStatus.Vazgecildi &&
                                !titlesInTarget.Contains(o.Title))
                    .ToList();

                var result = new CarryOverResultViewModel
                {
                    SkippedObjectiveCount = sourceObjectives.Count - toCarry.Count
                };

                if (toCarry.Count == 0)
                {
                    return new SuccessDataResult<CarryOverResultViewModel>(result, Messages.ObjectivesCarriedOver);
                }

                await _unitOfWork.BeginTransactionAsync();

                foreach (var source in toCarry)
                {
                    var copy = new OkrObjective
                    {
                        CompanyId = source.CompanyId,
                        Title = source.Title,
                        Weight = source.Weight,
                        Progress = 0,
                        StatusId = (int)OkrStatus.DevamEdiyor,
                        PeriodId = model.ToPeriodId,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow,
                        IsActive = true
                    };

                    await _objectiveDal.AddAsync(copy);

                    await _okrObjectiveUserDal.AddAsync(new OkrObjectiveUser
                    {
                        UserId = userId,
                        OkrObjectiveId = copy.Id,
                        IsActive = true
                    });

                    var keyResults = await _keyResultDal.GetAllAsync(kr =>
                        kr.OkrObjectiveId == source.Id && kr.IsActive);

                    foreach (var keyResult in keyResults)
                    {
                        var startValue = CarriedStartValue(keyResult);

                        await _keyResultDal.AddAsync(new KeyResult
                        {
                            StartValue = startValue,
                            CurrentValue = startValue,
                            TargetValue = keyResult.TargetValue,
                            Unit = keyResult.Unit,
                            Title = keyResult.Title,
                            Weight = keyResult.Weight,
                            OwnerId = userId,
                            OkrObjectiveId = copy.Id,
                            Progress = 0,
                            // The old target date is in the past by definition, so
                            // the copy is due at the end of the cycle it moved into.
                            TargetDate = targetPeriod.EndDate,
                            CreatedDate = DateTime.UtcNow,
                            UpdatedDate = DateTime.UtcNow,
                            IsActive = true
                        });

                        result.CopiedKeyResultCount++;
                    }

                    // A department objective hangs off a company objective. The one
                    // it hung off belongs to the cycle being left behind, so the copy
                    // looks for its counterpart in the cycle being moved into - the
                    // same title, carried over by whoever owns the company OKRs.
                    // Without this the copy rolls up to nothing.
                    var sourceLink = await _companyObjective_OkrObjectiveDal
                        .GetAsync(l => l.ObjectiveId == source.Id && l.IsActive);

                    if (sourceLink is not null)
                    {
                        var sourceCompanyObjective = await _companyObjectiveDal
                            .GetAsync(co => co.Id == sourceLink.CompanyObjectiveId);

                        var counterpart = sourceCompanyObjective is null
                            ? null
                            : (await _companyObjectiveDal.GetAllAsync(co =>
                                    co.IsActive && co.PeriodId == model.ToPeriodId))
                                .FirstOrDefault(co => string.Equals(
                                    co.Title, sourceCompanyObjective.Title, StringComparison.OrdinalIgnoreCase));

                        if (counterpart is not null)
                        {
                            await _companyObjective_OkrObjectiveDal.AddAsync(new CompanyObjectiveOkrObjective
                            {
                                CompanyObjectiveId = counterpart.Id,
                                ObjectiveId = copy.Id,
                                IsActive = true
                            });

                            result.LinkedToCompanyObjectiveCount++;
                        }
                    }

                    result.CopiedObjectiveCount++;
                }

                await _unitOfWork.CommitTransactionAsync();

                await _auditLog.RecordAsync(AuditAction.ObjectivesCarriedOver, nameof(Period), model.ToPeriodId,
                    AuditMessages.SummaryObjectivesCarriedOver,
                    [result.CopiedObjectiveCount, targetPeriod.Name]);

                return new SuccessDataResult<CarryOverResultViewModel>(result, Messages.ObjectivesCarriedOver);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.CarryOverObjectivesAsync failed for user {UserId}.", userId);
                await _unitOfWork.RollbackTransactionAsync();

                return new ErrorDataResult<CarryOverResultViewModel>(
                    Messages.ObjectivesCarryOverFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// The new cycle picks a measured key result up where the last one left it.
        /// One that had reached its target starts over from its first value, since
        /// there would be nothing left to measure otherwise.
        /// </summary>
        private static decimal? CarriedStartValue(KeyResult keyResult)
        {
            if (keyResult.StartValue is not decimal start ||
                keyResult.TargetValue is not decimal target ||
                keyResult.CurrentValue is not decimal current)
            {
                return null;
            }

            return KeyResultMeasure.ProgressOf(start, target, current) >= 100 ? start : current;
        }

        /// <summary>Ownership lives in the OkrObjectiveUser link table.</summary>
        private async Task<List<int>> OwnerIdsAsync(int objectiveId) =>
            (await _okrObjectiveUserDal.GetAllAsync(ou => ou.OkrObjectiveId == objectiveId && ou.IsActive))
                .Select(ou => ou.UserId)
                .OfType<int>()
                .ToList();

        public async Task<IDataResult<List<OkrObjectiveViewModel>>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null)
        {
            // Personal objectives are visible to their owner and to whoever leads
            // them; an Admin sees everyone's.
            if (!await _teamAccess.CanViewOkrsOfAsync(userId))
            {
                return new ErrorDataResult<List<OkrObjectiveViewModel>>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                var objective = await _objectiveDal.GetOkrObjectivesByUserIdAsync(userId, periodId);

                // A user with no objectives yet is an empty list, not a 404.
                if (objective is null or { Count: 0 })
                {
                    return new SuccessDataResult<List<OkrObjectiveViewModel>>([], Messages.ObjectivesListedSuccess);
                }

                var objectiveViewModel = _mapper.Map<List<OkrObjectiveViewModel>>(objective);
                var totalWeight = objective.Where(co => co.StatusId == 1 || co.StatusId == 2).Sum(co => co.Weight);

                foreach (var objectives in objectiveViewModel)
                {
                    objectives.TotalWeight = totalWeight;
                }
                return new SuccessDataResult<List<OkrObjectiveViewModel>>(objectiveViewModel, Messages.ObjectivesListedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.GetOkrObjectivesByUserIdAsync failed.");
                return new ErrorDataResult<List<OkrObjectiveViewModel>>(Messages.ObjectivesListedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateDepartmentOkrObjectiveAsync(UpdateDepartmentOkrObjectiveViewModel objectiveViewModel, int id)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var existingObjective = await _objectiveDal.GetAsync(o => o.Id == id);

                if (existingObjective == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                // A department objective belongs to the manager who filed it, and
                // managing some other department is no claim on it.
                if (!await _teamAccess.CanEditOkrsOfAsync(await OwnerIdsAsync(id)))
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (await _periodService.IsPeriodClosedAsync(existingObjective.PeriodId))
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                var linkError = await CheckCompanyObjectiveLinkAsync(objectiveViewModel.CompanyObjectiveId, existingObjective.PeriodId);
                if (linkError is not null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return linkError;
                }

                existingObjective.Title = objectiveViewModel.Title;
                existingObjective.Weight = objectiveViewModel.Weight;
                existingObjective.UpdatedDate = DateTime.UtcNow;
                existingObjective.StatusId = objectiveViewModel.StatusId;

                await _objectiveDal.UpdateAsync(existingObjective);

                // Move the existing link rather than handing EF a new instance with a
                // default key, which it treats as an insert and duplicates the row.
                var existingLink = await _companyObjective_OkrObjectiveDal
                    .GetAsync(link => link.ObjectiveId == existingObjective.Id);

                // The company objective this one is leaving; it needs its figure
                // worked out again without it.
                int? previousCompanyObjectiveId = null;

                if (existingLink is null)
                {
                    await _companyObjective_OkrObjectiveDal.AddAsync(new CompanyObjectiveOkrObjective
                    {
                        CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId,
                        ObjectiveId = existingObjective.Id,
                        IsActive = true
                    });
                }
                else if (existingLink.CompanyObjectiveId != objectiveViewModel.CompanyObjectiveId || !existingLink.IsActive)
                {
                    if (existingLink.IsActive)
                    {
                        previousCompanyObjectiveId = existingLink.CompanyObjectiveId;
                    }

                    existingLink.CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId;
                    existingLink.IsActive = true;
                    await _companyObjective_OkrObjectiveDal.UpdateAsync(existingLink);
                }

                await _unitOfWork.CommitTransactionAsync();

                // Weight and the link both change what the company objective above
                // reads - the one it joined, and the one it left.
                await _progressRollup.RecalculateForObjectiveAsync(id);

                if (previousCompanyObjectiveId is int leftBehind && leftBehind != objectiveViewModel.CompanyObjectiveId)
                {
                    try
                    {
                        await _progressRollup.RecalculateForCompanyObjectiveAsync(leftBehind);
                    }
                    catch (Exception ex)
                    {
                        // The move is saved; a failure here leaves the old figure stale
                        // rather than failing the caller's update.
                        _logger.LogError(ex, "Rolling up company objective {CompanyObjectiveId} after a relink failed.", leftBehind);
                    }
                }

                return new SuccessResult(Messages.ObjectiveUpdatedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.UpdateDepartmentOkrObjectiveAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.ObjectiveUpdatedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateOkrObjectiveAsync(UpdateOkrObjectiveViewModel objectiveViewModel, int id)
        {
            try
            {
                var existingObjective = await _objectiveDal.GetAsync(o => o.Id == id);

                if (existingObjective == null)
                {
                    return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
                }

                if (!await _teamAccess.CanEditOkrsOfAsync(await OwnerIdsAsync(id)))
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                if (await _periodService.IsPeriodClosedAsync(existingObjective.PeriodId))
                {
                    return new ErrorResult(Messages.PeriodIsClosed, (int)HttpStatusCode.BadRequest);
                }

                // Only update fields that are provided (partial update support)
                if (objectiveViewModel.Title != null)
                    existingObjective.Title = objectiveViewModel.Title;
                if (objectiveViewModel.Weight.HasValue)
                    existingObjective.Weight = objectiveViewModel.Weight.Value;
                if (objectiveViewModel.StatusId.HasValue)
                    existingObjective.StatusId = objectiveViewModel.StatusId.Value;
                // Progress is derived once the objective has key results; accepting
                // a value here would only be overwritten by the next rollup.
                if (objectiveViewModel.Progress.HasValue &&
                    !await _progressRollup.ObjectiveProgressIsDerivedAsync(id))
                {
                    existingObjective.Progress = objectiveViewModel.Progress.Value;
                }

                existingObjective.UpdatedDate = DateTime.UtcNow;

                await _objectiveDal.UpdateAsync(existingObjective);

                // Weight and progress both change what the company objective above
                // this one should read.
                await _progressRollup.RecalculateForObjectiveAsync(id);

                return new SuccessResult(Messages.ObjectiveUpdatedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.UpdateOkrObjectiveAsync failed.");
                return new ErrorResult(Messages.ObjectiveUpdatedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// A department objective may only count towards a company objective that
        /// exists and sits in the same cycle. Linked across cycles, one quarter's
        /// work would move another quarter's number.
        /// </summary>
        /// <summary>
        /// The company of whoever is calling. An objective belongs to its owner's
        /// company, and the owner of a new one is always the caller.
        /// </summary>
        private async Task<int> CallerCompanyIdAsync() =>
            (await _userDal.GetAsync(u => u.Id == _currentUser.UserId))?.CompanyId ?? Company.DefaultCompanyId;

        private async Task<IResult?> CheckCompanyObjectiveLinkAsync(int companyObjectiveId, int? periodId)
        {
            var companyObjective = await _companyObjectiveDal.GetAsync(co => co.Id == companyObjectiveId && co.IsActive);

            if (companyObjective is null)
            {
                return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            if (companyObjective.PeriodId != periodId)
            {
                return new ErrorResult(Messages.CompanyObjectiveInOtherPeriod, (int)HttpStatusCode.BadRequest);
            }

            // Only a company's own objectives count towards its goals. Callers
            // held to one company cannot see another's; this covers the rest.
            if (await CallerCompanyIdAsync() != companyObjective.CompanyId)
            {
                return new ErrorResult(Messages.CompanyObjectiveNotFound, (int)HttpStatusCode.NotFound);
            }

            return null;
        }
    }
}