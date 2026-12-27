using AutoMapper;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Cryptography;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Concrete;
using OkrManagement.Business.Constants;
using OkrManagement.Business.Extensions;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;

using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.Concrete
{
    public class UserManager : IUserService
    {
        private readonly IUserDal _userDal;
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRoleDal _roleDal;
        private readonly IRoleDal _roles;
        private readonly IOkrObjectiveUserDal _okrObjectiveUserDal;
        private readonly IKeyResultDal _keyResultDal;
        private readonly ISuggestionDal _suggestionDal;
        private readonly IOkrObjectiveTransactionDal _okrObjectiveTransactionDal;
        private readonly IKeyResultTransactionDal _keyResultTransactionDal;
        private readonly IKeyResultOkrObjectiveDal _keyResultOkrObjectiveDal;
        private readonly IRefreshTokenDal _refreshTokenDal;
        private readonly IAuditLogService _auditLog;
        private readonly ICurrentUserService _currentUser;
        private readonly ILogger<UserManager> _logger;
        private readonly IDepartmentDal _departmentDal;
        private readonly ICompanyScope _companyScope;
        private readonly ILoginAttemptLimiter _loginAttempts;

        public UserManager(
            IUserDal userDal, 
            IMapper mapper, 
            IUnitOfWork unitOfWork, 
            IUserRoleDal roleDal,
            IRoleDal roles,
            IOkrObjectiveUserDal okrObjectiveUserDal,
            IKeyResultDal keyResultDal,
            ISuggestionDal suggestionDal,
            IOkrObjectiveTransactionDal okrObjectiveTransactionDal,
            IKeyResultTransactionDal keyResultTransactionDal,
            IKeyResultOkrObjectiveDal keyResultOkrObjectiveDal,
            IRefreshTokenDal refreshTokenDal,
            IAuditLogService auditLog,
            ICurrentUserService currentUser,
            ILogger<UserManager> logger,
            IDepartmentDal departmentDal,
            ICompanyScope companyScope,
            ILoginAttemptLimiter loginAttempts)
        {
            _loginAttempts = loginAttempts;
            _departmentDal = departmentDal;
            _companyScope = companyScope;
            _currentUser = currentUser;
            _userDal = userDal;
            _mapper = mapper;
            _unitOfWork = unitOfWork;
            _roleDal = roleDal;
            _roles = roles;
            _okrObjectiveUserDal = okrObjectiveUserDal;
            _keyResultDal = keyResultDal;
            _suggestionDal = suggestionDal;
            _okrObjectiveTransactionDal = okrObjectiveTransactionDal;
            _keyResultTransactionDal = keyResultTransactionDal;
            _keyResultOkrObjectiveDal = keyResultOkrObjectiveDal;
            _refreshTokenDal = refreshTokenDal;
            _auditLog = auditLog;
            _logger = logger;
        }

        /// <summary>
        /// Handing out a role other than the plain user role is how someone
        /// becomes an admin, so it needs the same permission as assigning one.
        /// </summary>
        private bool CanGrantRoles() =>
            _currentUser.IsInRole(AppRoles.Admin) ||
            _currentUser.HasPermission(AppPermissions.For(AppPermissions.Users, AppPermissions.Delete));

        /// <summary>
        /// A manager has to exist, and must not be the user or anyone who already
        /// reports to the user: the reporting line would loop, and every walk of
        /// the organisation tree would never end.
        /// </summary>
        private async Task<bool> IsValidManagerAsync(int userId, int managerId, int companyId)
        {
            // An administrator sees every company; a reporting line never
            // crosses from one into another.
            var direct = await _userDal.GetAsync(u => u.Id == managerId);
            if (direct is null || direct.CompanyId != companyId)
            {
                return false;
            }

            var seen = new HashSet<int> { userId };
            int? current = managerId;

            while (current is not null)
            {
                if (!seen.Add(current.Value))
                {
                    return false;
                }

                var step = current.Value;
                var manager = await _userDal.GetAsync(u => u.Id == step);
                if (manager is null)
                {
                    return false;
                }

                current = manager.ManagerID;
            }

            return true;
        }

        /// <summary>No department, or one of the given company's.</summary>
        private async Task<bool> IsDepartmentInCompanyAsync(int? departmentId, int companyId)
        {
            if (departmentId is not > 0)
            {
                return true;
            }

            var department = await _departmentDal.GetAsync(d => d.Id == departmentId.Value);
            return department is not null && department.CompanyId == companyId;
        }

        public async Task<IResult> CreateUserAsync(CreateUserViewModel userViewModel)
        {
            try
            {
                if (userViewModel.RoleId > 0 && userViewModel.RoleId != (int)EnumRole.User && !CanGrantRoles())
                {
                    return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                }

                // The company being worked in: the caller's own, or the one an
                // administrator picked.
                var companyId = _companyScope.CurrentCompanyId ?? Company.DefaultCompanyId;

                if (userViewModel.ManagerID is > 0 &&
                    (await _userDal.GetAsync(u => u.Id == userViewModel.ManagerID.Value))?.CompanyId != companyId)
                {
                    return new ErrorResult(Messages.ManagerInvalid, (int)HttpStatusCode.BadRequest);
                }

                if (!await IsDepartmentInCompanyAsync(userViewModel.DepartmentID, companyId))
                {
                    return new ErrorResult(Messages.DepartmentInvalid, (int)HttpStatusCode.BadRequest);
                }

                // Check if email already exists
                // Unique across every company, not only the one the caller sees.
                if ((await _userDal.GetTakenEmailsAsync([userViewModel.EmailAddress])).Count > 0)
                {
                    return new ErrorResult(Messages.EmailAlreadyRegistered, (int)HttpStatusCode.BadRequest);
                }

                await _unitOfWork.BeginTransactionAsync();

                var user = new User
                {
                    FirstName = userViewModel.FirstName.Trim(),
                    LastName = userViewModel.LastName.Trim(),
                    EmailAddress = userViewModel.EmailAddress.Trim(),
                    PasswordHash = PasswordHasher.Hash(userViewModel.Password),
                    DepartmentID = userViewModel.DepartmentID is > 0 ? userViewModel.DepartmentID : null,
                    ManagerID = userViewModel.ManagerID is > 0 ? userViewModel.ManagerID : null,
                    CompanyId = companyId,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    UpdatedDate = DateTime.UtcNow
                };

                user.NormalizedSearch = SearchNormalizer.Combine(
                    user.FirstName, user.LastName, user.EmailAddress);

                await _userDal.AddAsync(user);

                var userRole = new UserRole
                {
                    UserId = user.Id,
                    RoleId = userViewModel.RoleId > 0 ? userViewModel.RoleId : (int)EnumRole.User,
                    IsActive = true,
                };

                await _roleDal.AddAsync(userRole);

                await _unitOfWork.CommitTransactionAsync();
                await _auditLog.RecordAsync(AuditAction.UserCreated, nameof(User), user.Id,
                    AuditMessages.SummaryUserCreated,
                    [$"{user.FirstName} {user.LastName}", user.EmailAddress]);

                return new SuccessResult(Messages.UserAdded);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.CreateUserAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.UserAddedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> UpdateUserAsync(int id, UpdateUserViewModel userViewModel)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var user = await _userDal.GetAsync(u => u.Id == id);
                if (user == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                // Update user profile fields if provided
                if (!string.IsNullOrWhiteSpace(userViewModel.FirstName))
                    user.FirstName = userViewModel.FirstName;
                if (!string.IsNullOrWhiteSpace(userViewModel.LastName))
                    user.LastName = userViewModel.LastName;
                if (!string.IsNullOrWhiteSpace(userViewModel.EmailAddress))
                {
                    var emailAddress = userViewModel.EmailAddress.Trim();

                    // A change of case alone is still this person's own address.
                    if (user.EmailAddress != emailAddress)
                    {
                        if (!string.Equals(user.EmailAddress, emailAddress, StringComparison.OrdinalIgnoreCase) &&
                            (await _userDal.GetTakenEmailsAsync([emailAddress])).Count > 0)
                        {
                            await _unitOfWork.RollbackTransactionAsync();
                            return new ErrorResult(
                                Messages.EmailTakenByAnotherUser, (int)HttpStatusCode.BadRequest);
                        }
                        user.EmailAddress = emailAddress;
                    }
                }
                if (userViewModel.DepartmentID.HasValue)
                {
                    if (!await IsDepartmentInCompanyAsync(userViewModel.DepartmentID, user.CompanyId))
                    {
                        await _unitOfWork.RollbackTransactionAsync();
                        return new ErrorResult(Messages.DepartmentInvalid, (int)HttpStatusCode.BadRequest);
                    }

                    user.DepartmentID = userViewModel.DepartmentID > 0 ? userViewModel.DepartmentID : null;
                }

                // Only when the caller names one: an update that leaves it out
                // keeps the reporting line. 0 removes the manager.
                if (userViewModel.ManagerID.HasValue)
                {
                    var managerId = userViewModel.ManagerID.Value;

                    if (managerId <= 0)
                    {
                        user.ManagerID = null;
                    }
                    else if (managerId != user.ManagerID)
                    {
                        if (!await IsValidManagerAsync(id, managerId, user.CompanyId))
                        {
                            await _unitOfWork.RollbackTransactionAsync();
                            return new ErrorResult(Messages.ManagerInvalid, (int)HttpStatusCode.BadRequest);
                        }

                        user.ManagerID = managerId;
                    }
                }

                // Changing someone's role is the same act as assigning one, which
                // takes Users.Delete; Users.Edit alone must not make anyone an admin.
                if (userViewModel.RoleId.HasValue && !CanGrantRoles())
                {
                    var currentRoles = await _roleDal.GetAllAsync(ur => ur.UserId == id);
                    var unchanged = currentRoles.Count == 1 && currentRoles[0].RoleId == userViewModel.RoleId.Value;

                    if (!unchanged)
                    {
                        await _unitOfWork.RollbackTransactionAsync();
                        return new ErrorResult(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
                    }
                }

                var wasActive = user.IsActive;

                if (userViewModel.IsActive.HasValue)
                {
                    user.IsActive = userViewModel.IsActive.Value;

                    // Deactivating someone has to invalidate their live tokens, the
                    // same way a password change does.
                    if (wasActive != user.IsActive)
                    {
                        user.SecurityStamp = Guid.NewGuid().ToString("N");
                    }
                }

                // Any of the three may have changed; recomputing all of them is
                // cheaper than working out which.
                user.NormalizedSearch = SearchNormalizer.Combine(
                    user.FirstName, user.LastName, user.EmailAddress);

                user.UpdatedDate = DateTime.UtcNow;
                await _userDal.UpdateAsync(user);

                // Roles are replaced only when the caller named one. Without this
                // guard, an update that omits RoleId assigned role 0.
                if (userViewModel.RoleId.HasValue)
                {
                    var existingRoles = await _roleDal.GetAllAsync(ur => ur.UserId == id);
                    foreach (var role in existingRoles)
                    {
                        await _roleDal.HardDeleteAsync(role);
                    }

                    var newUserRole = new UserRole
                    {
                        UserId = id,
                        RoleId = userViewModel.RoleId.Value,
                        IsActive = user.IsActive
                    };
                    await _roleDal.AddAsync(newUserRole);
                }

                await _unitOfWork.CommitTransactionAsync();

                // An account being switched off is the thing someone will come
                // looking for later, so it is recorded as that rather than as a
                // generic update.
                if (wasActive != user.IsActive)
                {
                    await _auditLog.RecordAsync(
                        user.IsActive ? AuditAction.UserReactivated : AuditAction.UserDeactivated,
                        nameof(User), id,
                        user.IsActive
                            ? AuditMessages.SummaryUserReactivated
                            : AuditMessages.SummaryUserDeactivated,
                        [user.EmailAddress]);
                }
                else
                {
                    await _auditLog.RecordAsync(AuditAction.UserUpdated, nameof(User), id,
                        AuditMessages.SummaryUserUpdated,
                        [$"{user.FirstName} {user.LastName}", user.EmailAddress]);
                }

                return new SuccessResult(Messages.UserUpdated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.UpdateUserAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.UserUpdatedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<string>> ResetPasswordAsync(int userId)
        {
            try
            {
                var user = await _userDal.GetAsync(u => u.Id == userId);
                if (user is null)
                {
                    return new ErrorDataResult<string>(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                var temporaryPassword = GenerateTemporaryPassword();

                user.PasswordHash = PasswordHasher.Hash(temporaryPassword);
                user.MustChangePassword = true;
                user.UpdatedDate = DateTime.UtcNow;

                // Whoever held the old password loses every live session with it.
                user.SecurityStamp = Guid.NewGuid().ToString("N");

                await _userDal.UpdateAsync(user);
                await _refreshTokenDal.RevokeAllForUserAsync(user.Id);

                // The temporary password must work now, even if the old one was tried too often.
                _loginAttempts.Reset(user.EmailAddress);

                await _auditLog.RecordAsync(AuditAction.PasswordReset, nameof(User), user.Id,
                    AuditMessages.SummaryPasswordReset, [user.EmailAddress]);

                return new SuccessDataResult<string>(temporaryPassword, Messages.PasswordReset);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.ResetPasswordAsync failed for user {UserId}.", userId);
                return new ErrorDataResult<string>(Messages.PasswordResetFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// Readable enough to pass along by hand, random enough not to be worth
        /// guessing in the minutes before it is replaced. Ambiguous characters are
        /// left out so nobody types l for 1.
        /// </summary>
        private static string GenerateTemporaryPassword()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

            return RandomNumberGenerator.GetString(alphabet, 14);
        }

        public async Task<IResult> DeleteUserAsync(int id)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync();

                var user = await _userDal.GetAsync(u => u.Id == id);
                if (user == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                // 1. Delete User Roles (Hard Delete)
                var userRoles = await _roleDal.GetAllAsync(ur => ur.UserId == id);
                foreach (var role in userRoles)
                {
                    await _roleDal.HardDeleteAsync(role);
                }

                // 2. Update Subordinates (Set ManagerID to null)
                var subordinates = await _userDal.GetAllAsync(u => u.ManagerID == id);
                foreach (var subordinate in subordinates)
                {
                    subordinate.ManagerID = null;
                    await _userDal.UpdateAsync(subordinate);
                }

                // 3. Delete KeyResult related data owned by this user
                var ownedKeyResults = await _keyResultDal.GetAllAsync(kr => kr.OwnerId == id);
                foreach (var kr in ownedKeyResults)
                {
                    // Delete KeyResultTransactions for this key result
                    var krTransactions = await _keyResultTransactionDal.GetAllAsync(t => t.KeyResultId == kr.Id);
                    foreach (var t in krTransactions)
                        await _keyResultTransactionDal.HardDeleteAsync(t);

                    // Delete KeyResultOkrObjectives for this key result
                    var krOkrObjectives = await _keyResultOkrObjectiveDal.GetAllAsync(kro => kro.KeyResultId == kr.Id);
                    foreach (var kro in krOkrObjectives)
                        await _keyResultOkrObjectiveDal.HardDeleteAsync(kro);

                    // Delete Suggestions for this key result
                    var suggestions = await _suggestionDal.GetAllAsync(s => s.KeyResultId == kr.Id);
                    foreach (var s in suggestions)
                        await _suggestionDal.HardDeleteAsync(s);

                    // Delete the key result itself
                    await _keyResultDal.HardDeleteAsync(kr);
                }

                // 4. Delete Suggestions where user is sender or receiver
                var userSuggestions = await _suggestionDal.GetAllAsync(s => s.SenderId == id || s.ReceiverId == id);
                foreach (var s in userSuggestions)
                    await _suggestionDal.HardDeleteAsync(s);

                // 5. Delete OkrObjectiveTransactions by this user
                var okrTransactions = await _okrObjectiveTransactionDal.GetAllAsync(t => t.UpdatedByUserId == id);
                foreach (var t in okrTransactions)
                    await _okrObjectiveTransactionDal.HardDeleteAsync(t);

                // 6. Delete KeyResultTransactions by this user (where they are the updater)
                var keyResultTransactions = await _keyResultTransactionDal.GetAllAsync(t => t.UpdatedByUserId == id);
                foreach (var t in keyResultTransactions)
                    await _keyResultTransactionDal.HardDeleteAsync(t);

                // 7. Delete OkrObjectiveUser links
                var okrObjectiveUsers = await _okrObjectiveUserDal.GetAllAsync(ou => ou.UserId == id);
                foreach (var ou in okrObjectiveUsers)
                    await _okrObjectiveUserDal.HardDeleteAsync(ou);

                // 8. Hard Delete User
                await _userDal.HardDeleteAsync(user);

                await _unitOfWork.CommitTransactionAsync();
                await _auditLog.RecordAsync(AuditAction.UserDeleted, nameof(User), id,
                    AuditMessages.SummaryUserDeleted,
                    [$"{user.FirstName} {user.LastName}", user.EmailAddress]);

                return new SuccessResult(Messages.UserDeleted);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.DeleteUserAsync failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorResult(Messages.UserDeleteFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task<string> RoleNameAsync(int roleId) =>
            (await _roles.GetAsync(r => r.Id == roleId))?.Name ?? string.Empty;

        public async Task<IResult> AssignRoleAsync(int userId, int roleId)
        {
            try
            {
                var user = await _userDal.GetAsync(u => u.Id == userId);
                if (user == null)
                {
                    return new ErrorResult(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }

                // Check if user already has this role
                var existingRole = await _roleDal.GetAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
                if (existingRole != null)
                {
                    return new ErrorResult(Messages.RoleAlreadyAssigned, (int)HttpStatusCode.BadRequest);
                }

                var userRole = new UserRole
                {
                    UserId = userId,
                    RoleId = roleId,
                    IsActive = true
                };

                await _roleDal.AddAsync(userRole);

                // The role and permission claims in any live token are now stale.
                user.SecurityStamp = Guid.NewGuid().ToString("N");
                await _userDal.UpdateAsync(user);

                await _auditLog.RecordAsync(AuditAction.RoleAssigned, nameof(UserRole), userId,
                    AuditMessages.SummaryRoleAssigned, [user.EmailAddress, await RoleNameAsync(roleId)]);

                return new SuccessResult(Messages.RoleAssigned);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.AssignRoleAsync failed.");
                return new ErrorResult(Messages.RoleAssignFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IResult> RemoveRoleAsync(int userId, int roleId)
        {
            try
            {
                var userRole = await _roleDal.GetAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
                if (userRole == null)
                {
                    return new ErrorResult(Messages.RoleNotAssigned, (int)HttpStatusCode.NotFound);
                }

                await _roleDal.HardDeleteAsync(userRole);

                var user = await _userDal.GetAsync(u => u.Id == userId);
                if (user is not null)
                {
                    // The role and permission claims in any live token are now stale.
                    user.SecurityStamp = Guid.NewGuid().ToString("N");
                    await _userDal.UpdateAsync(user);
                }

                await _auditLog.RecordAsync(AuditAction.RoleRemoved, nameof(UserRole), userId,
                    AuditMessages.SummaryRoleRemoved, [user?.EmailAddress ?? string.Empty, await RoleNameAsync(roleId)]);

                return new SuccessResult(Messages.RoleRemoved);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.RemoveRoleAsync failed.");
                return new ErrorResult(Messages.RoleRemoveFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<PagedResult<UserViewModel>>> GetUsersPageAsync(string? search, int? page, int? pageSize)
        {
            try
            {
                var (normalizedPage, normalizedPageSize) = PagedResult<UserViewModel>.Normalize(page, pageSize);

                var users = await _userDal.GetUsersPageAsync(search, normalizedPage, normalizedPageSize);

                return new SuccessDataResult<PagedResult<UserViewModel>>(users, Messages.UsersListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.GetUsersPageAsync failed.");
                return new ErrorDataResult<PagedResult<UserViewModel>>(Messages.UserListedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<UserStatsViewModel>> GetStatsAsync()
        {
            try
            {
                return new SuccessDataResult<UserStatsViewModel>(await _userDal.GetStatsAsync(), Messages.UsersListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.GetStatsAsync failed.");
                return new ErrorDataResult<UserStatsViewModel>(Messages.UserListedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<UserDetailViewModel>> GetUserDetailByIdAsync(int id)
        {
            // Everyone else gets 403 whether or not the id exists, so the endpoint
            // cannot be walked to map the directory Users.View guards.
            if (!await CanReadUserAsync(id))
            {
                return new ErrorDataResult<UserDetailViewModel>(Messages.NotAuthorized, (int)HttpStatusCode.Forbidden);
            }

            try
            {
                var user = await _userDal.GetUserDetailsByIdAsync(id);
                if (user == null)
                {
                    return new ErrorDataResult<UserDetailViewModel>(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }
                var userViewModel = _mapper.Map<UserDetailViewModel>(user);
                return new SuccessDataResult<UserDetailViewModel>(userViewModel, Messages.UserListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.GetUserDetailByIdAsync failed.");
                return new ErrorDataResult<UserDetailViewModel>(Messages.UserListedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>
        /// A user's record - e-mail, roles, manager, colleagues - is read by that
        /// user, by anyone above them in the reporting line (the organisation tree
        /// reads each report it draws), or by anyone holding Users.View.
        /// </summary>
        private async Task<bool> CanReadUserAsync(int userId)
        {
            var callerId = _currentUser.UserId;
            if (userId == callerId || _currentUser.CanViewUsers())
            {
                return true;
            }

            // Walk up from the target; the caller may read anyone below them. The
            // visited set stops a manager loop someone typed into the data.
            var visited = new HashSet<int> { userId };
            var managerId = (await _userDal.GetAsync(u => u.Id == userId))?.ManagerID;

            while (managerId is int next && visited.Add(next))
            {
                if (next == callerId)
                {
                    return true;
                }

                managerId = (await _userDal.GetAsync(u => u.Id == next))?.ManagerID;
            }

            return false;
        }

        public async Task<IDataResult<List<ManagerViewModel>>> GetSubordinatesAsync(int managerId)
        {
            try
            {
                var subordinates = await _userDal.GetSubordinatesAsync(managerId);
                if (subordinates == null)
                {
                    return new ErrorDataResult<List<ManagerViewModel>>(Messages.UserNotFound, (int)HttpStatusCode.NotFound);
                }
                var usersViewModel = _mapper.Map<List<ManagerViewModel>>(subordinates);
                return new SuccessDataResult<List<ManagerViewModel>>(usersViewModel, Messages.UserListed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserManager.GetSubordinatesAsync failed.");
                return new ErrorDataResult<List<ManagerViewModel>>(Messages.UserListedFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<int?> GetManagerIdByEmailAsync(string email)
        {
            var user = await _userDal.GetAsync(u => u.EmailAddress == email);
            return user?.Id;
        }

        public async Task<UserSummaryViewModel> GetUserByEmailAsync(string emailAddress)
        {
            var user = await _userDal.GetAsync(u => u.EmailAddress == emailAddress);
            return _mapper.Map<UserSummaryViewModel>(user);
        }

        public async Task<string> GetUserRoleAsync(int userId)
        {
            var userRole = await _userDal.GetUserRoleNameAsync(userId);
            return userRole;
        }

    }
}