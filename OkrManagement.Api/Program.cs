using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OkrManagement.Api.Extensions;
using OkrManagement.Api.Services;
using OkrManagement.Business.Extensions;
using OkrManagement.Common.Security;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Extensions;
using OkrManagement.DataAccess.Seed;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "FrontendOrigins";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddAuthorizationBuilder()
    // Every endpoint requires authentication unless it opts out with [AllowAnonymous].
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())
    .AddPolicy(AppPolicies.ManageUsers, p => p.RequireModulePermission(AppPermissions.Users))
    .AddPolicy(AppPolicies.ManageRoles, p => p.RequireModulePermission(AppPermissions.Roles))
    .AddPolicy(AppPolicies.ManageDepartments, p => p.RequireModulePermission(AppPermissions.Departments))
    .AddPolicy(AppPolicies.ManagePeriods, p => p.RequireModulePermission(AppPermissions.Periods))
    .AddPolicy(AppPolicies.ViewAuditLogs, p => p.RequireModulePermission(AppPermissions.AuditLogs))
    .AddPolicy(AppPolicies.ViewReports, p => p.RequireModulePermission(AppPermissions.Reports))
    .AddPolicy(AppPolicies.ManageCompanyOkrs, p => p.RequireModulePermission(AppPermissions.CompanyOkrs))
    .AddPolicy(AppPolicies.ManageTeamOkrs, p => p.RequireModulePermission(AppPermissions.TeamOkrs))
    .AddPolicy(AppPolicies.ViewOrganizationTree, p => p.RequireModulePermission(AppPermissions.OrganizationTree));

builder.Services.AddBusinessServices();
builder.Services.AddDataAccessServices(builder.Configuration);
builder.Services.AddCurrentUser();
builder.Services.AddHostedService<DueKeyResultNotifier>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "OKR Management API", Version = "v1" });

    // Lets Swagger UI send the bearer token, so protected endpoints are testable there.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the token returned by POST /api/Auth/login."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Apply pending migrations and seed reference data on startup.
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var context = scope.ServiceProvider.GetRequiredService<OkrManagementContext>();

    try
    {
        await context.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(context);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database migration or seeding failed. The API will start but data access will not work.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicyName);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

/// <summary>Exposed so integration tests can boot the API with WebApplicationFactory.</summary>
public partial class Program;
