using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Security;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Department;

namespace OkrManagement.Business.Concrete
{
    public class DepartmentManager : IDepartmentService
    {
        private readonly IDepartmentDal _departmentDal;
        private readonly IUserDal _userDal;
        private readonly IMapper _mapper;
        private readonly ILogger<DepartmentManager> _logger;
        private readonly ICompanyScope _companyScope;
        private readonly IAuditLogService _auditLog;
        private readonly IUserRoleDal _userRoleDal;
        private readonly IRoleDal _roleDal;

        public DepartmentManager(IDepartmentDal departmentDal, IUserDal userDal, IMapper mapper,
            ILogger<DepartmentManager> logger, ICompanyScope companyScope, IAuditLogService auditLog,
            IUserRoleDal userRoleDal, IRoleDal roleDal)
        {
            _userRoleDal = userRoleDal;
            _roleDal = roleDal;
            _companyScope = companyScope;
            _auditLog = auditLog;
            _departmentDal = departmentDal;
            _userDal = userDal;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IDataResult<List<DepartmentViewModel>>> GetAllDepartmentsAsync()
        {
            try
            {
                var departments = await _departmentDal.GetAllAsync(d => d.IsActive);
                var departmentViewModels = _mapper.Map<List<DepartmentViewModel>>(departments);

                var managerIds = departments
                    .Where(d => d.DepartmentManagerID != null)
                    .Select(d => d.DepartmentManagerID!.Value)
                    .Distinct()
                    .ToList();

                if (managerIds.Count > 0)
                {
                    var names = (await _userDal.GetAllAsync(u => managerIds.Contains(u.Id)))
                        .ToDictionary(u => u.Id, u => $"{u.FirstName} {u.LastName}");

                    foreach (var viewModel in departmentViewModels)
                    {
                        if (viewModel.DepartmentManagerId is int managerId && names.TryGetValue(managerId, out var name))
                        {
                            viewModel.DepartmentManagerName = name;
                        }
                    }
                }
                return new SuccessDataResult<List<DepartmentViewModel>>(departmentViewModels, "Departmanlar listelendi.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.GetAllDepartmentsAsync failed.");
                return new ErrorDataResult<List<DepartmentViewModel>>(
                    "Departmanlar listelenirken bir hata oluştu.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }

        public async Task<IResult> CreateDepartmentAsync(DepartmentViewModel departmentViewModel)
        {
            try
            {
                // Names are unique within a company, not across them.
                var companyId = _companyScope.CurrentCompanyId ?? Company.DefaultCompanyId;
                var existing = await _departmentDal.GetAsync(d => d.CompanyId == companyId && d.Name.ToLower() == departmentViewModel.Name.ToLower() && d.IsActive);
                if (existing != null)
                {
                    return new ErrorResult("Bu isimde bir departman zaten mevcut.", (int)HttpStatusCode.BadRequest);
                }

                var department = _mapper.Map<Department>(departmentViewModel);
                department.CreatedDate = DateTime.UtcNow;
                department.UpdatedDate = DateTime.UtcNow;
                department.IsActive = true;
                department.CompanyId = companyId;
                department.NormalizedName = SearchNormalizer.Normalize(department.Name);
                await _departmentDal.AddAsync(department);

                return new SuccessResult(Messages.DepartmentAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.CreateDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentAddFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateDepartmentAsync(int id, DepartmentViewModel departmentViewModel)
        {
            try
            {
                var department = await _departmentDal.GetAsync(d => d.Id == id);
                if (department == null)
                {
                    return new ErrorResult(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check duplicate name (case-insensitive, excluding current)
                if (!string.IsNullOrWhiteSpace(departmentViewModel.Name) &&
                    !department.Name.Equals(departmentViewModel.Name, StringComparison.OrdinalIgnoreCase))
                {
                    var duplicate = await _departmentDal.GetAsync(d => d.CompanyId == department.CompanyId && d.Name.ToLower() == departmentViewModel.Name.ToLower() && d.Id != id && d.IsActive);
                    if (duplicate != null)
                    {
                        return new ErrorResult("Bu isimde bir departman zaten mevcut.", (int)HttpStatusCode.BadRequest);
                    }
                }

                department.Name = departmentViewModel.Name;
                department.NormalizedName = SearchNormalizer.Normalize(department.Name);
                department.UpdatedDate = DateTime.UtcNow;
                await _departmentDal.UpdateAsync(department);

                return new SuccessResult(Messages.DepartmentUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.UpdateDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentUpdateFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> DeleteDepartmentAsync(int id)
        {
            try
            {
                var department = await _departmentDal.GetAsync(d => d.Id == id);
                if (department == null)
                {
                    return new ErrorResult(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check if any active users belong to this department
                var usersInDept = await _userDal.GetAllAsync(u => u.DepartmentID == id && u.IsActive);
                if (usersInDept.Any())
                {
                    return new ErrorResult(
                        Messages.DepartmentHasActiveUsers,
                        (int)HttpStatusCode.BadRequest,
                        [usersInDept.Count]
                    );
                }

                await _departmentDal.HardDeleteAsync(department);
                return new SuccessResult(Messages.DepartmentDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.DeleteDepartmentAsync failed.");
                return new ErrorResult(Messages.DepartmentDeleteFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> SetDepartmentManagerAsync(int id, int? userId)
        {
            try
            {
                var department = await _departmentDal.GetAsync(d => d.Id == id && d.IsActive);
                if (department == null)
                {
                    return new ErrorResult(Messages.DepartmentNotFound, (int)HttpStatusCode.NotFound);
                }

                User? manager = null;
                if (userId is int managerId)
                {
                    // Someone of the department's own company, and still working there.
                    manager = await _userDal.GetAsync(u =>
                        u.Id == managerId && u.IsActive && u.CompanyId == department.CompanyId);

                    if (manager == null)
                    {
                        return new ErrorResult(Messages.DepartmentManagerInvalid, (int)HttpStatusCode.BadRequest);
                    }
                }

                var managerName = manager is null ? null : $"{manager.FirstName} {manager.LastName}";

                if (department.DepartmentManagerID != userId)
                {
                    department.DepartmentManagerID = userId;
                    department.UpdatedDate = DateTime.UtcNow;
                    await _departmentDal.UpdateAsync(department);

                    if (manager is null)
                    {
                        await _auditLog.RecordAsync(AuditAction.DepartmentManagerChanged, nameof(Department), department.Id,
                            AuditMessages.SummaryDepartmentManagerCleared, [department.Name]);
                    }
                    else
                    {
                        await _auditLog.RecordAsync(AuditAction.DepartmentManagerChanged, nameof(Department), department.Id,
                            AuditMessages.SummaryDepartmentManagerSet, [department.Name, managerName]);
                    }
                }

                if (manager is null)
                {
                    return new SuccessResult(Messages.DepartmentManagerCleared, [department.Name]);
                }

                // Saved either way, but someone whose roles do not let them add team
                // objectives cannot set the department's yet; say so.
                return await CanAddTeamObjectivesAsync(manager.Id)
                    ? new SuccessResult(Messages.DepartmentManagerSet, [department.Name, managerName])
                    : new SuccessResult(Messages.DepartmentManagerSetNeedsRole, [department.Name, managerName]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DepartmentManager.SetDepartmentManagerAsync failed.");
                return new ErrorResult(Messages.DepartmentUpdateFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task<bool> CanAddTeamObjectivesAsync(int userId)
        {
            var roleIds = (await _userRoleDal.GetAllAsync(ur => ur.UserId == userId && ur.IsActive))
                .Select(ur => ur.RoleId)
                .ToList();

            if (roleIds.Count == 0)
            {
                return false;
            }

            var needed = AppPermissions.For(AppPermissions.TeamOkrs, AppPermissions.Add);

            return (await _roleDal.GetAllAsync(r => roleIds.Contains(r.Id)))
                .Any(r => r.Name == AppRoles.Admin ||
                          (r.Permissions ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                              .Contains(needed, StringComparer.OrdinalIgnoreCase));
        }

        public async Task<int?> GetDepartmentIdByNameAsync(string departmentName)
        {
            var department = await _departmentDal.GetAsync(d => d.Name == departmentName);
            return department?.Id;
        }

        public async Task<bool> IsUserDepartmentManagerAsync(int id)
        {
            var departmentmanager = await _departmentDal.GetAsync(d => d.DepartmentManagerID == id);
            return departmentmanager != null;
        }
    }
}