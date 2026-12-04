using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using OkrManagement.Common.Security;
using OkrManagement.Core.Utilities;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.Entity.Concrete;


namespace OkrManagement.DataAccess.Seed
{
    public static class DatabaseSeeder
    {
        /// <param name="context">The database to fill.</param>
        /// <param name="password">
        /// The password every seeded account gets. Null keeps the documented demo
        /// passwords (admin-seed-password, ...), which only a local or test database may have.
        /// </param>
        /// <param name="requirePassword">
        /// Refuse to create accounts without <paramref name="password"/>: a public
        /// deployment must never open with passwords printed in the README.
        /// </param>
        public static async Task SeedAsync(OkrManagementContext context, string? password = null, bool requirePassword = false)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                password = null;
            }

            // Seed Roles
            if (!await context.Roles.AnyAsync())
            {
                var roles = new List<Role>
                {
                    NewRole(AppRoles.Admin, [
                        .. AppPermissions.AllFor(AppPermissions.Users),
                        .. AppPermissions.AllFor(AppPermissions.Roles),
                        .. AppPermissions.AllFor(AppPermissions.Departments),
                        .. AppPermissions.AllFor(AppPermissions.Periods),
                        AppPermissions.For(AppPermissions.AuditLogs, AppPermissions.View),
                        AppPermissions.For(AppPermissions.Reports, AppPermissions.View),
                        .. AppPermissions.AllFor(AppPermissions.CompanyOkrs),
                        .. AppPermissions.AllFor(AppPermissions.TeamOkrs),
                        AppPermissions.For(AppPermissions.OrganizationTree, AppPermissions.View)
                    ]),
                    NewRole(AppRoles.Manager, [
                        AppPermissions.For(AppPermissions.Users, AppPermissions.View),
                        AppPermissions.For(AppPermissions.Departments, AppPermissions.View),
                        AppPermissions.For(AppPermissions.TeamOkrs, AppPermissions.View),
                        AppPermissions.For(AppPermissions.TeamOkrs, AppPermissions.Add),
                        AppPermissions.For(AppPermissions.TeamOkrs, AppPermissions.Edit),
                        AppPermissions.For(AppPermissions.OrganizationTree, AppPermissions.View),
                        // A manager runs their own end-of-quarter review.
                        AppPermissions.For(AppPermissions.Reports, AppPermissions.View)
                    ]),
                    NewRole(AppRoles.User, [
                        AppPermissions.For(AppPermissions.OrganizationTree, AppPermissions.View)
                    ])
                };
                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();
            }

            // Seed Departments
            if (!await context.Departments.AnyAsync())
            {
                var departments = new List<Department>
                {
                    new Department { Name = "IT Department", IsActive = true },
                    new Department { Name = "Engineering", IsActive = true },
                    new Department { Name = "QA", IsActive = true }
                };
                await context.Departments.AddRangeAsync(departments);
                await context.SaveChangesAsync();
            }

            // Seed Statuses
            if (!await context.Statuses.AnyAsync())
            {
                var statuses = new List<Status>
                {
                    new Status { StatusName = "Devam Ediyor", IsActive = true },
                    new Status { StatusName = "Tamamlandı", IsActive = true },
                    new Status { StatusName = "Vazgeçildi", IsActive = true }
                };
                await context.Statuses.AddRangeAsync(statuses);
                await context.SaveChangesAsync();
            }

            // Seed Users
            if (!await context.Users.AnyAsync())
            {
                if (password is null && requirePassword)
                {
                    throw new InvalidOperationException(
                        "Seed:Password is not set. Outside Development the seeded accounts take their " +
                        "password from it (environment variable Seed__Password); no accounts were created.");
                }

                string PasswordOr(string demoPassword) => HashPassword(password ?? demoPassword);

                var users = new List<User>
                {
                    new User
                    {
                        FirstName = "Admin",
                        LastName = "User",
                        EmailAddress = "admin@example.com",
                        PasswordHash = PasswordOr("admin-seed-password"),
                        DepartmentID = 1,
                        ManagerID = null,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow
                    },
                    new User
                    {
                        FirstName = "John",
                        LastName = "Manager",
                        EmailAddress = "manager@example.com",
                        PasswordHash = PasswordOr("manager-seed-password"),
                        DepartmentID = 2,
                        ManagerID = 1,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow
                    },
                    new User
                    {
                        FirstName = "Jane",
                        LastName = "Developer",
                        EmailAddress = "user@example.com",
                        PasswordHash = PasswordOr("user-seed-password"),
                        DepartmentID = 2,
                        ManagerID = 2,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow
                    },
                    new User
                    {
                        FirstName = "Test",
                        LastName = "User",
                        EmailAddress = "test@example.com",
                        PasswordHash = PasswordOr("test-seed-password"),
                        DepartmentID = 3,
                        ManagerID = 2,
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow,
                        UpdatedDate = DateTime.UtcNow
                    }
                };

                await context.Users.AddRangeAsync(users);
                await context.SaveChangesAsync();
            }

            // Seed UserRoles
            if (!await context.UserRoles.AnyAsync())
            {
                var userRoles = new List<UserRole>
                {
                    // Admin has only Admin role
                    new UserRole { UserId = 1, RoleId = 1, IsActive = true },
                    // Manager has Manager role
                    new UserRole { UserId = 2, RoleId = 2, IsActive = true },
                    // User has User role
                    new UserRole { UserId = 3, RoleId = 3, IsActive = true },
                    // Test has User role
                    new UserRole { UserId = 4, RoleId = 3, IsActive = true }
                };

                await context.UserRoles.AddRangeAsync(userRoles);
                await context.SaveChangesAsync();
            }

            // Seed Periods
            if (!await context.Periods.AnyAsync())
            {
                var today = DateTime.UtcNow;

                await context.Periods.AddRangeAsync(
                    Quarter(today.AddMonths(-3), isCurrent: false),
                    Quarter(today, isCurrent: true),
                    Quarter(today.AddMonths(3), isCurrent: false));

                await context.SaveChangesAsync();
            }

            // Searchable copies for rows written before the column existed, and for
            // the seeded rows above. Idempotent: only empty values are filled.
            var usersWithoutSearch = await context.Users
                .Where(u => u.NormalizedSearch == "")
                .ToListAsync();

            foreach (var user in usersWithoutSearch)
            {
                user.NormalizedSearch = SearchNormalizer.Combine(
                    user.FirstName, user.LastName, user.EmailAddress);
            }

            var auditLogsWithoutSearch = await context.AuditLogs
                .Where(a => a.NormalizedSearch == "")
                .ToListAsync();

            foreach (var entry in auditLogsWithoutSearch)
            {
                entry.NormalizedSearch = SearchNormalizer.Combine(
                    entry.Summary, entry.ActorEmail, entry.EntityType);
            }

            var departmentsWithoutSearch = await context.Departments
                .Where(d => d.NormalizedName == "")
                .ToListAsync();

            foreach (var department in departmentsWithoutSearch)
            {
                department.NormalizedName = SearchNormalizer.Normalize(department.Name);
            }

            if (usersWithoutSearch.Count > 0 || departmentsWithoutSearch.Count > 0 ||
                auditLogsWithoutSearch.Count > 0)
            {
                await context.SaveChangesAsync();
            }

            // Departments are seeded before users, so they cannot name a manager
            // at the time. Without one, IsUserDepartmentManagerAsync is false for
            // everyone and the department objective flow rejects every caller.
            // Idempotent: only departments still missing a manager are touched.
            var departmentsWithoutManager = await context.Departments
                .Where(d => d.DepartmentManagerID == null)
                .ToListAsync();

            if (departmentsWithoutManager.Count > 0)
            {
                // Each demo manager runs the department they belong to, and the
                // teams whose members report to them.
                var managerEmailByDepartment = new Dictionary<string, string>
                {
                    ["IT Department"] = "admin@example.com",
                    ["Engineering"] = "manager@example.com",
                    ["QA"] = "manager@example.com"
                };

                var userIdByEmail = await context.Users
                    .ToDictionaryAsync(u => u.EmailAddress, u => u.Id);

                var assigned = false;

                foreach (var department in departmentsWithoutManager)
                {
                    if (managerEmailByDepartment.TryGetValue(department.Name, out var email) &&
                        userIdByEmail.TryGetValue(email, out var userId))
                    {
                        department.DepartmentManagerID = userId;
                        assigned = true;
                    }
                }

                if (assigned)
                {
                    await context.SaveChangesAsync();
                }
            }

            // Seed Company Objectives
            if (!await context.CompanyObjectives.AnyAsync())
            {
                var companyObjectives = new List<CompanyObjective>
                {
                    new CompanyObjective
                    {
                        IsActive = true,
                        Title = "Müşteri Memnuniyetini Artır",
                        Weight = 30,
                        Progress = 65,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-30),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new CompanyObjective
                    {
                        IsActive = true,
                        Title = "Yeni Ürün Lansmanı Yap",
                        Weight = 40,
                        Progress = 45,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-25),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new CompanyObjective
                    {
                        IsActive = true,
                        Title = "Takım Verimliliğini Artır",
                        Weight = 30,
                        Progress = 80,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-20),
                        UpdatedDate = DateTime.UtcNow
                    }
                };

                await context.CompanyObjectives.AddRangeAsync(companyObjectives);
                await context.SaveChangesAsync();
            }

            // Seed OKR Objectives for each user
            if (!await context.OkrObjectives.AnyAsync())
            {
                var okrObjectives = new List<OkrObjective>
                {
                    // Admin User OKRs
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Sistem Altyapısını Güçlendir",
                        Weight = 40,
                        Progress = 70,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-20),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Güvenlik Standartlarını Yükselt",
                        Weight = 30,
                        Progress = 55,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-18),
                        UpdatedDate = DateTime.UtcNow
                    },
                    // Manager User OKRs
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Takım Performansını İyileştir",
                        Weight = 35,
                        Progress = 60,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-15),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Proje Teslim Süresini Azalt",
                        Weight = 35,
                        Progress = 75,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-14),
                        UpdatedDate = DateTime.UtcNow
                    },
                    // Jane Developer OKRs
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Frontend Geliştirme Eğitimini Tamamla",
                        Weight = 25,
                        Progress = 85,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-12),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Kod Kalitesini Artır",
                        Weight = 25,
                        Progress = 50,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-10),
                        UpdatedDate = DateTime.UtcNow
                    },
                    // Test User OKRs
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Test Otomasyonunu Geliştir",
                        Weight = 30,
                        Progress = 40,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-8),
                        UpdatedDate = DateTime.UtcNow
                    },
                    new OkrObjective
                    {
                        IsActive = true,
                        Title = "Bug Sayısını Azalt",
                        Weight = 30,
                        Progress = 65,
                        StatusId = 1,
                        CreatedDate = DateTime.UtcNow.AddDays(-6),
                        UpdatedDate = DateTime.UtcNow
                    }
                };

                await context.OkrObjectives.AddRangeAsync(okrObjectives);
                await context.SaveChangesAsync();
            }

            // Seed OkrObjectiveUser (link OKRs to users)
            if (!await context.OkrObjectiveUsers.AnyAsync())
            {
                var okrObjectiveUsers = new List<OkrObjectiveUser>
                {
                    // Admin owns OKRs 1 and 2
                    new OkrObjectiveUser { OkrObjectiveId = 1, UserId = 1, IsActive = true },
                    new OkrObjectiveUser { OkrObjectiveId = 2, UserId = 1, IsActive = true },
                    // Manager owns OKRs 3 and 4
                    new OkrObjectiveUser { OkrObjectiveId = 3, UserId = 2, IsActive = true },
                    new OkrObjectiveUser { OkrObjectiveId = 4, UserId = 2, IsActive = true },
                    // Jane Developer owns OKRs 5 and 6
                    new OkrObjectiveUser { OkrObjectiveId = 5, UserId = 3, IsActive = true },
                    new OkrObjectiveUser { OkrObjectiveId = 6, UserId = 3, IsActive = true },
                    // Test User owns OKRs 7 and 8
                    new OkrObjectiveUser { OkrObjectiveId = 7, UserId = 4, IsActive = true },
                    new OkrObjectiveUser { OkrObjectiveId = 8, UserId = 4, IsActive = true }
                };

                await context.OkrObjectiveUsers.AddRangeAsync(okrObjectiveUsers);
                await context.SaveChangesAsync();
            }

            // Seed Key Results for each OKR Objective
            if (!await context.KeyResults.AnyAsync())
            {
                var keyResults = new List<KeyResult>
                {
                    // Key Results for OKR 1 (Admin - Sistem Altyapısı)
                    new KeyResult { Title = "Sunucu uptime %99.9'a çıkar", OwnerId = 1, OkrObjectiveId = 1, Progress = 80, TargetDate = DateTime.UtcNow.AddDays(30), CreatedDate = DateTime.UtcNow.AddDays(-18), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Database optimizasyonu tamamla", OwnerId = 1, OkrObjectiveId = 1, Progress = 60, TargetDate = DateTime.UtcNow.AddDays(20), CreatedDate = DateTime.UtcNow.AddDays(-18), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 2 (Admin - Güvenlik)
                    new KeyResult { Title = "2FA sistemini kur", OwnerId = 1, OkrObjectiveId = 2, Progress = 100, TargetDate = DateTime.UtcNow.AddDays(15), CreatedDate = DateTime.UtcNow.AddDays(-16), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Güvenlik denetimi yap", OwnerId = 1, OkrObjectiveId = 2, Progress = 30, TargetDate = DateTime.UtcNow.AddDays(25), CreatedDate = DateTime.UtcNow.AddDays(-16), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 3 (Manager - Takım Performansı)
                    new KeyResult { Title = "Haftalık 1-on-1 toplantıları başlat", OwnerId = 2, OkrObjectiveId = 3, Progress = 100, TargetDate = DateTime.UtcNow.AddDays(7), CreatedDate = DateTime.UtcNow.AddDays(-14), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Takım eğitim programı oluştur", OwnerId = 2, OkrObjectiveId = 3, Progress = 50, TargetDate = DateTime.UtcNow.AddDays(40), CreatedDate = DateTime.UtcNow.AddDays(-14), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 4 (Manager - Proje Teslimi)
                    new KeyResult { Title = "Sprint süresini 2 haftaya düşür", OwnerId = 2, OkrObjectiveId = 4, Progress = 80, TargetDate = DateTime.UtcNow.AddDays(10), CreatedDate = DateTime.UtcNow.AddDays(-12), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Retrospective toplantıları düzenle", OwnerId = 2, OkrObjectiveId = 4, Progress = 70, TargetDate = DateTime.UtcNow.AddDays(5), CreatedDate = DateTime.UtcNow.AddDays(-12), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 5 (Jane - Frontend Eğitimi)
                    new KeyResult { Title = "React kursunu tamamla", OwnerId = 3, OkrObjectiveId = 5, Progress = 100, TargetDate = DateTime.UtcNow.AddDays(5), CreatedDate = DateTime.UtcNow.AddDays(-10), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "3 pratik proje yap", OwnerId = 3, OkrObjectiveId = 5, Progress = 66, TargetDate = DateTime.UtcNow.AddDays(20), CreatedDate = DateTime.UtcNow.AddDays(-10), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 6 (Jane - Kod Kalitesi)
                    new KeyResult { Title = "Code review süresini yarıya indir", OwnerId = 3, OkrObjectiveId = 6, Progress = 40, TargetDate = DateTime.UtcNow.AddDays(30), CreatedDate = DateTime.UtcNow.AddDays(-8), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Unit test coverage %80'e çıkar", OwnerId = 3, OkrObjectiveId = 6, Progress = 60, TargetDate = DateTime.UtcNow.AddDays(35), CreatedDate = DateTime.UtcNow.AddDays(-8), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 7 (Test User - Test Otomasyonu)
                    new KeyResult { Title = "Selenium test framework kur", OwnerId = 4, OkrObjectiveId = 7, Progress = 50, TargetDate = DateTime.UtcNow.AddDays(15), CreatedDate = DateTime.UtcNow.AddDays(-6), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "50 otomatik test yaz", OwnerId = 4, OkrObjectiveId = 7, Progress = 30, TargetDate = DateTime.UtcNow.AddDays(40), CreatedDate = DateTime.UtcNow.AddDays(-6), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    
                    // Key Results for OKR 8 (Test User - Bug Azaltma)
                    new KeyResult { Title = "Kritik bug sayısını 0'a indir", OwnerId = 4, OkrObjectiveId = 8, Progress = 80, TargetDate = DateTime.UtcNow.AddDays(10), CreatedDate = DateTime.UtcNow.AddDays(-4), UpdatedDate = DateTime.UtcNow, IsActive = true },
                    new KeyResult { Title = "Bug triage sürecini iyileştir", OwnerId = 4, OkrObjectiveId = 8, Progress = 50, TargetDate = DateTime.UtcNow.AddDays(20), CreatedDate = DateTime.UtcNow.AddDays(-4), UpdatedDate = DateTime.UtcNow, IsActive = true }
                };

                await context.KeyResults.AddRangeAsync(keyResults);
                await context.SaveChangesAsync();
            }

            // Seed CompanyObjectiveOkrObjective (link company objectives to user OKRs)
            if (!await context.CompanyObjectiveOkrObjectives.AnyAsync())
            {
                var links = new List<CompanyObjectiveOkrObjective>
                {
                    // Müşteri Memnuniyeti -> Güvenlik, Bug Azaltma
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 1, ObjectiveId = 2, IsActive = true },
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 1, ObjectiveId = 8, IsActive = true },
                    // Yeni Ürün Lansmanı -> Sistem Altyapısı, Kod Kalitesi
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 2, ObjectiveId = 1, IsActive = true },
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 2, ObjectiveId = 6, IsActive = true },
                    // Takım Verimliliği -> Takım Performansı, Proje Teslimi, Frontend Eğitimi, Test Otomasyonu
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 3, ObjectiveId = 3, IsActive = true },
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 3, ObjectiveId = 4, IsActive = true },
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 3, ObjectiveId = 5, IsActive = true },
                    new CompanyObjectiveOkrObjective { CompanyObjectiveId = 3, ObjectiveId = 7, IsActive = true }
                };

                await context.CompanyObjectiveOkrObjectives.AddRangeAsync(links);
                await context.SaveChangesAsync();
            }

            // Objectives seeded above, and any that predate periods, belong to the
            // open cycle. Idempotent: it only touches rows without a period.
            var currentPeriod = await context.Periods.FirstOrDefaultAsync(p => p.IsCurrent);
            if (currentPeriod is not null)
            {
                var companyObjectivesWithoutPeriod = await context.CompanyObjectives
                    .Where(co => co.PeriodId == null)
                    .ToListAsync();

                foreach (var objective in companyObjectivesWithoutPeriod)
                {
                    objective.PeriodId = currentPeriod.Id;
                }

                var okrObjectivesWithoutPeriod = await context.OkrObjectives
                    .Where(o => o.PeriodId == null)
                    .ToListAsync();

                foreach (var objective in okrObjectivesWithoutPeriod)
                {
                    objective.PeriodId = currentPeriod.Id;
                }

                if (companyObjectivesWithoutPeriod.Count > 0 || okrObjectivesWithoutPeriod.Count > 0)
                {
                    await context.SaveChangesAsync();
                }
            }
        }

        /// <summary>The calendar quarter the given date falls in, named like 2026-Q3.</summary>
        private static Period Quarter(DateTime reference, bool isCurrent)
        {
            var quarter = ((reference.Month - 1) / 3) + 1;
            var start = new DateTime(reference.Year, ((quarter - 1) * 3) + 1, 1, 0, 0, 0, DateTimeKind.Utc);

            return new Period
            {
                Name = $"{reference.Year}-Q{quarter}",
                StartDate = start,
                EndDate = start.AddMonths(3).AddDays(-1),
                IsCurrent = isCurrent,
                IsActive = true
            };
        }

        private static Role NewRole(string name, IEnumerable<string> permissions) => new()
        {
            Name = name,
            Permissions = string.Join(',', permissions),
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            UpdatedDate = DateTime.UtcNow
        };

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 10000,
                numBytesRequested: 32));

            return $"{Convert.ToBase64String(salt)}:{hashed}";
        }
    }
}
