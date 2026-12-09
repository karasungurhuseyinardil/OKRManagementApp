using Microsoft.EntityFrameworkCore;
using OkrManagement.Entity.Concrete;

namespace OkrManagement.DataAccess.Concrete.Context
{
    public class OkrManagementContext : DbContext
    {
        public OkrManagementContext(DbContextOptions<OkrManagementContext> options) : base(options)
        {
        }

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Note: deliberately no global IsActive query filter. Soft-deleted rows
            // must stay visible to the admin panel, which lists and reactivates
            // deactivated users. Queries filter on IsActive explicitly where needed.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(OkrManagementContext).Assembly);
        }
    }
}
