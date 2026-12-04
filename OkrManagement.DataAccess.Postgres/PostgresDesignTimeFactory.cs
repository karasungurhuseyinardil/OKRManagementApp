using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Extensions;

namespace OkrManagement.DataAccess.Postgres;

/// <summary>
/// Lets dotnet ef build the context for PostgreSQL without booting the API.
/// Adding a migration never connects, so the connection string is only a shape:
///
///   dotnet ef migrations add Name --project OkrManagement.DataAccess.Postgres --startup-project OkrManagement.DataAccess.Postgres
/// </summary>
public class PostgresDesignTimeFactory : IDesignTimeDbContextFactory<OkrManagementContext>
{
    public OkrManagementContext CreateDbContext(string[] args)
    {
        DatabaseProviders.UsePostgresTimestamps();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__OkrManagementContext")
            ?? "Host=localhost;Database=okr;Username=okr;Password=okr";

        var options = new DbContextOptionsBuilder<OkrManagementContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(ServiceRegistration.PostgresMigrationsAssembly))
            .Options;

        return new OkrManagementContext(options);
    }
}
