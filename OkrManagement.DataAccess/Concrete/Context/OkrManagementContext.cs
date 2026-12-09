using Microsoft.EntityFrameworkCore;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Entities.Concrete;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Context
{
    public class OkrManagementContext : DbContext
    {
        private readonly ICompanyScope _companyScope;

        /// <param name="companyScope">Which company reads and writes are held to; none for tooling and seeding.</param>
        public OkrManagementContext(DbContextOptions<OkrManagementContext> options, ICompanyScope? companyScope = null)
            : base(options)
        {
            _companyScope = companyScope ?? UnscopedCompanyScope.Instance;
        }

        /// <summary>
        /// The company every read is narrowed to, or null for none. Read by the
        /// query filters below on each query, so one model serves every caller.
        /// </summary>
        public int? FilterCompanyId => _companyScope.FilterCompanyId;

        public DbSet<Company> Companies => Set<Company>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Status> Statuses => Set<Status>();
        public DbSet<CompanyObjective> CompanyObjectives => Set<CompanyObjective>();
        public DbSet<OkrObjective> OkrObjectives => Set<OkrObjective>();
        public DbSet<CompanyObjectiveOkrObjective> CompanyObjectiveOkrObjectives => Set<CompanyObjectiveOkrObjective>();
        public DbSet<OkrObjectiveUser> OkrObjectiveUsers => Set<OkrObjectiveUser>();
        public DbSet<OkrObjectiveTransaction> OkrObjectiveTransactions => Set<OkrObjectiveTransaction>();
        public DbSet<KeyResult> KeyResults => Set<KeyResult>();
        public DbSet<KeyResultOkrObjective> KeyResultOkrObjectives => Set<KeyResultOkrObjective>();
        public DbSet<KeyResultTransaction> KeyResultTransactions => Set<KeyResultTransaction>();
        public DbSet<Suggestion> Suggestions => Set<Suggestion>();
        public DbSet<Period> Periods => Set<Period>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
        public DbSet<UserInvite> UserInvites => Set<UserInvite>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Note: deliberately no global IsActive query filter. Soft-deleted rows
            // must stay visible to the admin panel, which lists and reactivates
            // deactivated users. Queries filter on IsActive explicitly where needed.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(OkrManagementContext).Assembly);

            // Company isolation. Rows a company owns carry its id; rows hanging off
            // them are narrowed through the row they hang off. Periods, roles and
            // statuses are shared by every company.
            modelBuilder.Entity<Company>().HasQueryFilter(c => FilterCompanyId == null || c.Id == FilterCompanyId);
            modelBuilder.Entity<User>().HasQueryFilter(u => FilterCompanyId == null || u.CompanyId == FilterCompanyId);
            modelBuilder.Entity<Department>().HasQueryFilter(d => FilterCompanyId == null || d.CompanyId == FilterCompanyId);
            modelBuilder.Entity<CompanyObjective>().HasQueryFilter(c => FilterCompanyId == null || c.CompanyId == FilterCompanyId);
            modelBuilder.Entity<OkrObjective>().HasQueryFilter(o => FilterCompanyId == null || o.CompanyId == FilterCompanyId);
            modelBuilder.Entity<AuditLog>().HasQueryFilter(a => FilterCompanyId == null || a.CompanyId == FilterCompanyId);

            modelBuilder.Entity<UserRole>().HasQueryFilter(ur => FilterCompanyId == null || ur.User.CompanyId == FilterCompanyId);
            modelBuilder.Entity<UserInvite>().HasQueryFilter(i => FilterCompanyId == null || i.User.CompanyId == FilterCompanyId);
            modelBuilder.Entity<OkrObjectiveUser>().HasQueryFilter(x => FilterCompanyId == null || x.Objective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<CompanyObjectiveOkrObjective>().HasQueryFilter(x => FilterCompanyId == null || x.Objective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<OkrObjectiveTransaction>().HasQueryFilter(x => FilterCompanyId == null || x.Objective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<KeyResult>().HasQueryFilter(kr => FilterCompanyId == null || kr.OkrObjective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<KeyResultOkrObjective>().HasQueryFilter(x => FilterCompanyId == null || x.Objective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<KeyResultTransaction>().HasQueryFilter(x => FilterCompanyId == null || x.KeyResult.OkrObjective.CompanyId == FilterCompanyId);
            modelBuilder.Entity<Suggestion>().HasQueryFilter(s => FilterCompanyId == null || s.KeyResult.OkrObjective.CompanyId == FilterCompanyId);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyCompanyScope();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyCompanyScope();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// New rows with no company take the caller's. Then, for anyone held to
        /// one company, nothing written may name another: the filters stop reads
        /// crossing over, and this stops writes doing it.
        /// </summary>
        private void ApplyCompanyScope()
        {
            var current = _companyScope.CurrentCompanyId ?? Company.DefaultCompanyId;
            var held = _companyScope.IsCrossCompany ? null : _companyScope.FilterCompanyId;

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Added && entry.Entity is AuditLog log && log.CompanyId is null)
                {
                    log.CompanyId = _companyScope.FilterCompanyId;
                    continue;
                }

                if (entry.Entity is not ICompanyOwned owned)
                {
                    continue;
                }

                if (entry.State == EntityState.Added && owned.CompanyId == 0)
                {
                    owned.CompanyId = current;
                }

                if (held is int company &&
                    (entry.State == EntityState.Added || entry.State == EntityState.Modified) &&
                    owned.CompanyId != company)
                {
                    throw new InvalidOperationException(
                        $"A {entry.Entity.GetType().Name} of company {owned.CompanyId} cannot be written from company {company}.");
                }
            }
        }
    }
}
