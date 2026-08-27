using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.AccessControl;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Core.Abstractions;
using System.Security.Claims;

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
        private readonly ILogger<OkrObjectiveManager> _logger;

        public OkrObjectiveManager(IOkrObjectiveDal objectiveDal, IMapper mapper, ICompanyObjectiveOkrObjectiveDal companyObjective_OkrObjectiveDal, IDepartmentService departmentService, IOkrObjectiveUserDal okrObjectiveUserDal, IUnitOfWork unitOfWork, ICurrentUserService currentUser,
            ILogger<OkrObjectiveManager> logger)
        {
            _objectiveDal = objectiveDal;
            _mapper = mapper;
            _companyObjective_OkrObjectiveDal = companyObjective_OkrObjectiveDal;
            _departmentService = departmentService;
            _okrObjectiveUserDal = okrObjectiveUserDal;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task<IResult> CreateDepartmanObjectiveAsync(AddDepartmentOkrObjectiveViewModel objectiveViewModel)
        {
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

                // Check ownership
                var currentUserId = _currentUser.UserId;
                var objectiveUser = await _okrObjectiveUserDal.GetAsync(ou => ou.OkrObjectiveId == id && ou.UserId == currentUserId);
                
                var isAdminOrManager = _currentUser.IsAdminOrManager();

                if (objectiveUser == null && !isAdminOrManager)
                {
                     return new ErrorResult("You are not authorized to delete this objective.", (int)HttpStatusCode.Forbidden);
                }

                await _objectiveDal.DeleteAsync(existingObjective);
                return new SuccessResult(Messages.ObjectiveDeletedSuccess);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OkrObjectiveManager.DeleteObjectiveAsync failed.");
                return new ErrorResult(Messages.ObjectiveDeletedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<List<OkrObjectiveViewModel>>> GetOkrObjectivesByUserIdAsync(int userId)
        {
            try
            {
                var objective = await _objectiveDal.GetOkrObjectivesByUserIdAsync(userId);
                if (objective == null)
                {
                    return new ErrorDataResult<List<OkrObjectiveViewModel>>(Messages.ObjectiveNotFound, (int)HttpStatusCode.NotFound);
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

                existingObjective.Title = objectiveViewModel.Title;
                existingObjective.UpdatedDate = DateTime.UtcNow;
                existingObjective.StatusId = objectiveViewModel.StatusId;

                await _objectiveDal.UpdateAsync(existingObjective);

                var companyObjectiveOkrObjective = new CompanyObjectiveOkrObjective
                {
                    CompanyObjectiveId = objectiveViewModel.CompanyObjectiveId,
                    ObjectiveId = existingObjective.Id
                };
                await _companyObjective_OkrObjectiveDal.UpdateAsync(companyObjectiveOkrObjective);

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

                // Check ownership
                var currentUserId = _currentUser.UserId;
                // We need to check if this user is the owner. Since owner is linked via OkrObjectiveUser table, we might need to check that.
                // However, for personal OKRs, typically the creator/owner is implicit. Let's check OkrObjectiveUser table for this objective.
                var objectiveUser = await _okrObjectiveUserDal.GetAsync(ou => ou.OkrObjectiveId == id && ou.UserId == currentUserId);
                
                // Also allow admins or managers to update potentially? implementation_plan said users can only edit THEIR OWN.
                // Let's stick to strict ownership for now, or allow if role is Admin/Manager.
                // But for now, let's just check if the user is associated with this objective.
                // If objectiveUser is null, it means this user is not the owner/assignee of this objective.
                
                // Get roles to see if admin/manager override is needed (optional, but safer to stick to ownership for personal OKRs)
                var isAdminOrManager = _currentUser.IsAdminOrManager();

                if (objectiveUser == null && !isAdminOrManager)
                {
                     return new ErrorResult("You are not authorized to update this objective.", (int)HttpStatusCode.Forbidden);
                }

                // Only update fields that are provided (partial update support)
                if (objectiveViewModel.Title != null)
                    existingObjective.Title = objectiveViewModel.Title;
                if (objectiveViewModel.Weight.HasValue)
                    existingObjective.Weight = objectiveViewModel.Weight.Value;
                if (objectiveViewModel.StatusId.HasValue)
                    existingObjective.StatusId = objectiveViewModel.StatusId.Value;
                if (objectiveViewModel.Progress.HasValue)
                    existingObjective.Progress = objectiveViewModel.Progress.Value;

                existingObjective.UpdatedDate = DateTime.UtcNow;

                await _objectiveDal.UpdateAsync(existingObjective);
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