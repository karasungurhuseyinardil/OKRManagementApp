using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Concrete.EntityFramework;

namespace OkrManagement.DataAccess.Extensions
{
    public static class ServiceRegistration
    {
        /// <summary>The assembly that holds the PostgreSQL migrations.</summary>
        public const string PostgresMigrationsAssembly = "OkrManagement.DataAccess.Postgres";

        public static void AddDataAccessServices(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("OkrManagementContext");
            var provider = DatabaseProviders.Parse(configuration["Database:Provider"]);

            if (provider == DatabaseProvider.Postgres)
            {
                DatabaseProviders.UsePostgresTimestamps();
            }

            services.AddDbContext<OkrManagementContext>(options =>
            {
                if (provider == DatabaseProvider.Postgres)
                {
                    options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(PostgresMigrationsAssembly));
                }
                else
                {
                    options.UseSqlite(connectionString);
                }
            });

            services.AddScoped<IDepartmentDal, EfDepartmentDal>();
            services.AddScoped<IRoleDal, EfRoleDal>();
            services.AddScoped<IUserDal, EfUserDal>();
            services.AddScoped<ICompanyObjectiveDal, EfCompanyObjectiveDal>();
            services.AddScoped<IStatusDal, EfStatusDal>();
            services.AddScoped<IOkrObjectiveDal, EfOkrObjectiveDal>();
            services.AddScoped<ICompanyObjectiveOkrObjectiveDal, EfCompanyObjectiveOkrObjectiveDal>();
            services.AddScoped<IOkrObjectiveUserDal, EfOkrObjectiveUserDal>();
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IKeyResultDal, EfKeyResult>();
            services.AddScoped<ISuggestionDal, EfSuggestionDal>();
            services.AddScoped<IOkrObjectiveTransactionDal, EfOkrObjectiveTransactionDal>();
            services.AddScoped<IKeyResultOkrObjectiveDal, EfKeyResultOkrObjectiveDal>();
            services.AddScoped<IUserRoleDal, EfUserRoleDal>();
            services.AddScoped<IKeyResultTransactionDal, EfKeyResultTransactionDal>();
            services.AddScoped<IPeriodDal, EfPeriodDal>();
            services.AddScoped<INotificationDal, EfNotificationDal>();
            services.AddScoped<IAuditLogDal, EfAuditLogDal>();
            services.AddScoped<IReportDal, EfReportDal>();
            services.AddScoped<IDashboardDal, EfDashboardDal>();
            services.AddScoped<IRefreshTokenDal, EfRefreshTokenDal>();
            services.AddScoped<IPasswordResetTokenDal, EfPasswordResetTokenDal>();
        }
    }
}
