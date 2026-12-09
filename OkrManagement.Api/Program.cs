using OkrManagement.Business.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OkrManagement.Api.Extensions;
using Microsoft.AspNetCore.Mvc;
using OkrManagement.Api.Middleware;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;
using OkrManagement.Api.Services;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Extensions;
using OkrManagement.Common.Security;
using OkrManagement.DataAccess.Concrete.Context;
using OkrManagement.DataAccess.Extensions;
using OkrManagement.DataAccess.Seed;
using OkrManagement.Api.Controllers;
using OkrManagement.Api.Services.Email;
using System.Threading.RateLimiting;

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

var authorization = builder.Services.AddAuthorizationBuilder()
    // Every endpoint requires authentication unless it opts out with [AllowAnonymous].
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

// One policy per permission, registered from the same lists the seeder and the
// frontend matrix use, so a new module cannot arrive without its policies.
foreach (var module in AppPermissions.AllModules)
{
    foreach (var action in AppPermissions.AllActions)
    {
        // Roles and periods are shared by every company: changing one changes
        // it for all of them, which only a platform administrator may do.
        var sharedAcrossCompanies =
            (module == AppPermissions.Roles || module == AppPermissions.Periods) && action != AppPermissions.View;

        authorization.AddPolicy(
            AppPolicies.For(module, action),
            policy =>
            {
                if (sharedAcrossCompanies)
                {
                    policy.RequireRole(AppRoles.Admin);
                }
                else
                {
                    policy.RequirePermission(module, action);
                }
            });
    }
}

builder.Services.AddBusinessServices();
builder.Services.Configure<DashboardOptions>(builder.Configuration.GetSection(DashboardOptions.SectionName));
builder.Services.Configure<PasswordResetOptions>(builder.Configuration.GetSection(PasswordResetOptions.SectionName));
builder.Services.AddEmail(builder.Configuration);

// The password reset endpoints are anonymous and send e-mail, so they are
// limited per client address. The service also refuses a second e-mail to the
// same account within a minute, whatever address asks.
var passwordResetPermits = builder.Configuration.GetValue("PasswordReset:RequestsPerWindow", 10);
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(AuthController.PasswordResetRateLimit, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = passwordResetPermits,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        var localizer = context.HttpContext.RequestServices.GetRequiredService<IMessageLocalizer>();
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = localizer.Render(Messages.TooManyRequests) }, cancellationToken);
    };
});
builder.Services.AddDataAccessServices(builder.Configuration);
builder.Services.AddCurrentUser();
builder.Services.AddHostedService<DueKeyResultNotifier>();
builder.Services.AddHostedService<InviteMailer>();

builder.Services.AddControllers();

// For the host's health probe: up, and able to reach the database.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OkrManagementContext>();

// FluentValidation writes message keys; this is where they become sentences, in
// the language the request asked for. Shape stays { message, errors } so the
// client can show either the summary or the first field error.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var localizer = context.HttpContext.RequestServices.GetRequiredService<IMessageLocalizer>();

        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => localizer.Render(error.ErrorMessage))
                    .ToArray());

        return new BadRequestObjectResult(new
        {
            message = localizer.Render(Messages.ValidationFailed),
            errors
        });
    };
});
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
        await DatabaseSeeder.SeedAsync(context, password: app.Configuration["Seed:Password"]);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database migration or seeding failed. The API will start but data access will not work.");
    }

    // Four fictional demo companies with their people and OKRs, for trying the
    // app out. Off unless Seed:DemoData is true; adds only what is not there yet.
    if (app.Configuration.GetValue<bool>("Seed:DemoData"))
    {
        try
        {
            var added = await DemoDataSeeder.SeedAsync(context, app.Configuration["Seed:DemoPassword"]);
            if (added.Count > 0)
            {
                logger.LogInformation("Added demo companies: {Companies}.", string.Join(", ", added));
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Adding the demo companies failed. Nothing of the company that failed was kept.");
        }
    }

    // Progress typed in by hand - seed data, rows older than the rollup - can
    // disagree with the key results it is shown as derived from. Every write keeps
    // it right from then on; this settles what was already there.
    try
    {
        var corrected = await scope.ServiceProvider
            .GetRequiredService<IProgressRollupService>()
            .RecalculateAllAsync();

        if (corrected > 0)
        {
            logger.LogInformation("Recalculated progress on {Count} objectives that disagreed with what they are derived from.", corrected);
        }
    }
    catch (Exception ex)
    {
        // The figures stay as they were; the next write to each corrects it.
        logger.LogError(ex, "Recalculating progress on startup failed.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicyName);

// Before anything that speaks to a person, so every message downstream - results,
// validation errors, stored notifications - is worded in the requested language.
app.UseMiddleware<LanguageMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// After authorization, so it reads a principal that has already been checked.
app.UseMiddleware<MustChangePasswordMiddleware>();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

/// <summary>Exposed so integration tests can boot the API with WebApplicationFactory.</summary>
public partial class Program;
