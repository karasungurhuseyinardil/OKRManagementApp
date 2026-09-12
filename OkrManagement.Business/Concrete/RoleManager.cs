using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.Role;

namespace OkrManagement.Business.Concrete
{
    public class RoleManager : IRoleService
    {
        private readonly IRoleDal _roleDal;
        private readonly IUserRoleDal _userRoleDal;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLog;
        private readonly ILogger<RoleManager> _logger;

        public RoleManager(IRoleDal roleDal, IMapper mapper, IUserRoleDal userRoleDal,
            IAuditLogService auditLog, ILogger<RoleManager> logger)
        {
            _roleDal = roleDal;
            _mapper = mapper;
            _userRoleDal = userRoleDal;
            _auditLog = auditLog;
            _logger = logger;
        }

        public async Task<IDataResult<List<RoleViewModel>>> GetAllRolesAsync()
        {
            try
            {
                var role = await _roleDal.GetAllAsync(r => r.IsActive);
                var roles = _mapper.Map<List<RoleViewModel>>(role);
                return new SuccessDataResult<List<RoleViewModel>>(roles, Messages.RolesListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RoleManager.GetAllRolesAsync failed.");
                return new ErrorDataResult<List<RoleViewModel>>(
                    "Roller listelenirken bir hata oluştu.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }

        public async Task<IResult> CreateRoleAsync(RoleViewModel roleViewModel)
        {
            try
            {
                // Check if role already exists (case-insensitive)
                var existingRole = await _roleDal.GetAsync(r => r.Name.ToLower() == roleViewModel.Name.ToLower());
                if (existingRole != null)
                {
                    // If the role is soft-deleted, reactivate it with updated permissions
                    if (!existingRole.IsActive)
                    {
                        existingRole.IsActive = true;
                        existingRole.Permissions = roleViewModel.Permissions != null
                            ? string.Join(",", roleViewModel.Permissions)
                            : null;
                        existingRole.UpdatedDate = DateTime.UtcNow;
                        await _roleDal.UpdateAsync(existingRole);
                        return new SuccessResult("Role reactivated successfully.");
                    }

                    return new ErrorResult(
                        "This role already exists.",
                        (int)HttpStatusCode.BadRequest
                    );
                }

                var role = new Role
                {
                    Name = roleViewModel.Name,
                    Permissions = roleViewModel.Permissions != null
                        ? string.Join(",", roleViewModel.Permissions)
                        : null,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow
                };

                await _roleDal.AddAsync(role);
                await _auditLog.RecordAsync(AuditAction.RoleCreated, nameof(Role), role.Id,
                    $"Rol oluşturuldu: {role.Name}");

                return new SuccessResult("Role created successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RoleManager.CreateRoleAsync failed.");
                return new ErrorResult(
                    "An error occurred while creating the role.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }

        public async Task<IResult> UpdateRoleAsync(int id, RoleViewModel roleViewModel)
        {
            try
            {
                var role = await _roleDal.GetAsync(r => r.Id == id);
                if (role == null)
                {
                    return new ErrorResult(
                        "Role not found.",
                        (int)HttpStatusCode.NotFound
                    );
                }

                // Check for duplicate role name (case-insensitive, excluding current role)
                if (!string.IsNullOrWhiteSpace(roleViewModel.Name) && 
                    !role.Name.Equals(roleViewModel.Name, StringComparison.OrdinalIgnoreCase))
                {
                    var duplicateRole = await _roleDal.GetAsync(r => r.Name.ToLower() == roleViewModel.Name.ToLower() && r.Id != id);
                    if (duplicateRole != null)
                    {
                        return new ErrorResult(
                            "Bu isimde bir rol zaten mevcut.",
                            (int)HttpStatusCode.BadRequest
                        );
                    }
                }

                role.Name = roleViewModel.Name;
                role.Permissions = roleViewModel.Permissions != null
                    ? string.Join(",", roleViewModel.Permissions)
                    : null;
                role.IsActive = true;
                role.UpdatedDate = DateTime.UtcNow;

                await _roleDal.UpdateAsync(role);
                await _auditLog.RecordAsync(AuditAction.RoleUpdated, nameof(Role), id,
                    $"Rol güncellendi: {role.Name}");

                return new SuccessResult("Role updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RoleManager.UpdateRoleAsync failed.");
                return new ErrorResult(
                    "An error occurred while updating the role.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }

        public async Task<IResult> DeleteRoleAsync(int id)
        {
            try
            {
                var role = await _roleDal.GetAsync(r => r.Id == id);
                if (role == null)
                {
                    return new ErrorResult(
                        "Role not found.",
                        (int)HttpStatusCode.NotFound
                    );
                }

                // Don't allow deleting system roles (Admin, Manager, User)
                var systemRoles = new[] { "Admin", "Manager", "User" };
                if (systemRoles.Any(sr => sr.Equals(role.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    return new ErrorResult(
                        Messages.SystemRoleNotDeletable,
                        (int)HttpStatusCode.BadRequest,
                        [role.Name]
                    );
                }

                // Check for user assignments
                var assignedUsers = await _userRoleDal.GetAllAsync(ur => ur.RoleId == id);
                
                if (assignedUsers.Any())
                {
                    // If users are assigned, perform Soft Delete
                    await _roleDal.DeleteAsync(role);
                    return new SuccessResult("Role atanmış kullanıcılar olduğu için rol pasife alındı (Soft Delete).");
                }
                else
                {
                    // If no users, perform Hard Delete
                    await _roleDal.HardDeleteAsync(role);
                    return new SuccessResult("Role atanmış kullanıcı olmadığı için rol tamamen silindi (Hard Delete).");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RoleManager.DeleteRoleAsync failed.");
                return new ErrorResult(
                    "Rol silinirken bir hata oluştu.",
                    (int)HttpStatusCode.InternalServerError
                );
            }
        }
    }
}
