using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.DataAccess.Concrete.EntityFramework;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.User;

namespace OkrManagement.DataAccess.Concrete.EntityFramework
{
    public class EfUserDal : EfEntityRepositoryBase<User, OkrManagementContext>, IUserDal
    {
        private readonly OkrManagementContext _context;

        public EfUserDal(OkrManagementContext context) : base(context)
        {
            _context = context;
        }

        public async Task<string> GetUserRoleNameAsync(int userId)
        {
            var user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.UserRoles != null)
            {
                var roleNames = user.UserRoles
                .Where(ur => ur.IsActive)
                .Select(ur => ur.Role.Name)
                .Distinct()
                .ToList();

                return string.Join(", ", roleNames);
            }

            return "Unknown";
        }

        public async Task<UserDetailViewModel?> GetUserDetailsByIdAsync(int userId)
        {
            var user = await _context.Users
                .Include(u => u.Departments)
                .Include(u => u.Manager)
                .Include(u => u.UserRoles)
                .ThenInclude (ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user != null)
            {
                var colleagues = await _context.Users
                    .Where(u => u.ManagerID == user.ManagerID && u.Id != userId && u.IsActive)
                    .Select(u => new ManagerViewModel
                    {
                        Id = u.Id,
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                    })
                    .ToListAsync();

                return new UserDetailViewModel
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    StartWorkDate = user.StartWorkDate,
                    EmailAddress = user.EmailAddress,
                    DepartmentId = user.DepartmentID,
                    DepartmentName = user.Departments?.Name,
                    ManagerId = user.ManagerID,
                    ManagerName = user.Manager != null ? $"{user.Manager.FirstName} {user.Manager.LastName}" : "Menajeri yok",
                    ManagerDepartmentName = user.Manager?.Departments?.Name,
                    IsActive = user.IsActive,
                    Role = user.UserRoles.Where(ur => ur.IsActive).Select(ur => ur.Role.Name).ToList(),
                    Colleagues = colleagues
                };
            }

            return null;
        }

        public async Task<HashSet<string>> GetTakenEmailsAsync(IEnumerable<string> emails)
        {
            var wanted = emails.Select(e => e.Trim().ToLowerInvariant()).Distinct().ToList();

            var taken = await _context.Users
                .IgnoreQueryFilters()
                .Where(u => wanted.Contains(u.EmailAddress.ToLower()))
                .Select(u => u.EmailAddress.ToLower())
                .ToListAsync();

            return taken.ToHashSet();
        }

        public async Task<PagedResult<UserViewModel>> GetUsersPageAsync(string? search, int page, int pageSize)
        {
            var query = _context.Users.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Folded the same way the stored copies were, so "İlker", "ilker"
                // and "ILKER" all reach the same rows.
                var term = SearchNormalizer.Normalize(search);

                query = query.Where(u =>
                    u.NormalizedSearch.Contains(term) ||
                    (u.Departments != null && u.Departments.NormalizedName.Contains(term)));
            }

            // Counted before paging, so the client knows how many pages there are.
            var totalCount = await query.CountAsync();

            var users = await query
                // A stable order matters more than the particular one: without it
                // SQLite may hand back the same row on two different pages.
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(u => u.Company)
                .Include(u => u.Departments)
                .Include(u => u.Manager)
                .Include(u => u.UserRoles.Where(ur => ur.IsActive))
                .ThenInclude(ur => ur.Role)
                .ToListAsync();

            var userIds = users.Select(u => u.Id).ToList();
            var invites = await _context.UserInvites
                .AsNoTracking()
                .Where(i => userIds.Contains(i.UserId))
                .ToDictionaryAsync(i => i.UserId);

            static string? InviteStatus(UserInvite? invite) =>
                invite is null ? null
                : invite.SentDate is not null ? "sent"
                : invite.Attempts >= UserInvite.MaxAttempts ? "failed"
                : "pending";

            return new PagedResult<UserViewModel>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Items = users.Select(user => new UserViewModel
                {
                    InviteStatus = InviteStatus(invites.GetValueOrDefault(user.Id)),
                    InviteSentDate = invites.GetValueOrDefault(user.Id)?.SentDate,
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    StartWorkDate = user.StartWorkDate,
                    EmailAddress = user.EmailAddress,
                    CompanyId = user.CompanyId,
                    CompanyName = user.Company?.Name ?? string.Empty,
                    DepartmentId = user.DepartmentID,
                    DepartmentName = user.Departments?.Name ?? "-",
                    ManagerId = user.ManagerID,
                    ManagerName = user.Manager != null ? $"{user.Manager.FirstName} {user.Manager.LastName}" : "Menajeri yok",
                    IsActive = user.IsActive,
                    Role = user.UserRoles.Where(ur => ur.IsActive).Select(ur => ur.Role.Name).ToList()
                }).ToList()
            };
        }

        public async Task<UserStatsViewModel> GetStatsAsync()
        {
            // Four counts on the server beat shipping every user to the browser
            // so it can call .length on them.
            return new UserStatsViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                ActiveUsers = await _context.Users.CountAsync(u => u.IsActive),
                AdminCount = await _context.UserRoles
                    .CountAsync(ur => ur.IsActive && ur.Role.Name == AppRoles.Admin),
                ManagerCount = await _context.UserRoles
                    .CountAsync(ur => ur.IsActive && ur.Role.Name == AppRoles.Manager)
            };
        }

        public async Task<List<ManagerViewModel>> GetSubordinatesAsync(int managerId)
        {
            var users = await _context.Users
                .Where(u => u.ManagerID == managerId && u.IsActive)
                .ToListAsync();
            var userViewModels = users.Select(user => new ManagerViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
            }).ToList();

            return userViewModels;
        }
    }
}