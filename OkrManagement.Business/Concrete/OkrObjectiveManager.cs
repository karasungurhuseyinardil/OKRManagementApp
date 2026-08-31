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
using OkrManagement.ViewModel.Objective;
using OkrManagement.Core.Abstractions;

namespace OkrManagement.Business.Concrete
{
    public class OkrObjectiveManager : IOkrObjectiveService
    {
        private readonly IOkrObjectiveDal _objectiveDal;
        private readonly IMapper _mapper;
        private readonly ICompanyObjectiveOkrObjectiveDal _companyObjective_OkrObjectiveDal;
        private readonly IDepartmentService _departmentService;
        private readonly IOkrObjectiveUserDal _okrObjectiveUserDal;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPeriodService _periodService;
        private readonly IProgressRollupService _progressRollup;
        private readonly IAuditLogService _auditLog;
        private readonly ILogger<OkrObjectiveManager> _logger;

        public OkrObjectiveManager(IOkrObjectiveDal objectiveDal, IMapper mapper, ICompanyObjectiveOkrObjectiveDal companyObjective_OkrObjectiveDal, IDepartmentService departmentService, IOkrObjectiveUserDal okrObjectiveUserDal, IUnitOfWork unitOfWork, ICurrentUserService currentUser,
            IPeriodService periodService, IProgressRollupService progressRollup,
            IAuditLogService auditLog, ILogger<OkrObjectiveManager> logger)
        {
            _objectiveDal = objectiveDal;
            _mapper = mapper;
            _companyObjective_OkrObjectiveDal = companyObjective_OkrObjectiveDal;
            _departmentService = departmentService;
            _okrObjectiveUserDal = okrObjectiveUserDal;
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
                objective.Progress = 0;
                objective.CreatedDate = DateTime.UtcNow;
                objective.UpdatedDate = DateTime.UtcNow;
                objective.IsActive = true;
                objective.PeriodId = objectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();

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
                objective.Progress = 0;
                objective.CreatedDate = DateTime.UtcNow;
                objective.UpdatedDate = DateTime.UtcNow;
                objective.IsActive = true;
                objective.PeriodId = objectiveViewModel.PeriodId ?? await _periodService.GetCurrentPeriodIdAsync();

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

                var objectiveUser = await _okrObjectiveUserDal
                    .GetAsync(ou => ou.OkrObjectiveId == id && ou.UserId == _currentUser.UserId);

                if (objectiveUser == null && !_currentUser.CanDeleteOthersOkrs())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                await _objectiveDal.DeleteAsync(existingObjective);

                await _auditLog.RecordAsync(AuditAction.ObjectiveDeleted, nameof(OkrObjective), id,
                    $"Hedef silindi: {existingObjective.Title}");

                return new SuccessResult(Messages.ObjectiveDeletedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.DeleteObjectiveAsync failed.");
                return new ErrorResult(Messages.ObjectiveDeletedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<List<OkrObjectiveViewModel>>> GetOkrObjectivesByUserIdAsync(int userId, int? periodId = null)
        {
            // Personal objectives are visible to their owner; admins and managers
            // see everyone's, which is what the team and organization views need.
            if (userId != _currentUser.UserId && !_currentUser.CanViewOthersOkrs())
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
            // Department objectives belong to the department's manager; elevated
            // callers may edit them too. Checked here as well as at the endpoint,
            // so the rule holds for any caller of this service.
            if (!_currentUser.IsAdminOrManager() &&
                !await _departmentService.IsUserDepartmentManagerAsync(_currentUser.UserId))
            {
                return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var existingObjective = await _objectiveDal.GetAsync(o => o.Id == id);

                if (existingObjective == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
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

                if (existingLink is null)
                {
                    await _companyObjective_OkrObjectiveDal.AddAsync(new CompanyObjectiveOkrObjective
                    {
                        CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId,
                        ObjectiveId = existingObjective.Id,
                        IsActive = true
                    });
                }
                else if (existingLink.CompanyObjectiveId != objectiveViewModel.CompanyObjectiveId)
                {
                    existingLink.CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId;
                    await _companyObjective_OkrObjectiveDal.UpdateAsync(existingLink);
                }

                await _unitOfWork.CommitTransactionAsync();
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

                // Ownership lives in the OkrObjectiveUser link table; holding
                // TeamOKRs.Edit is what lets someone change an objective they do
                // not personally own.
                var objectiveUser = await _okrObjectiveUserDal
                    .GetAsync(ou => ou.OkrObjectiveId == id && ou.UserId == _currentUser.UserId);

                if (objectiveUser == null && !_currentUser.CanEditOthersOkrs())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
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
    }
}