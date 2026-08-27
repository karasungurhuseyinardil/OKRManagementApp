using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Concrete;
using OkrManagement.Business.MappingProfiles;
using OkrManagement.Business.Options;
using OkrManagement.Business.ValidationRules.FluentValidation.Authentication;

namespace OkrManagement.Business.Extensions
{
    public static class ServiceRegistration
    {
        /// <summary>
        /// Registers the business layer: domain services, mapping and validation.
        /// Authentication is registered separately by <see cref="AddJwtAuthentication"/>.
        /// </summary>
        public static IServiceCollection AddBusinessServices(this IServiceCollection services)
        {
            services.AddScoped<IAuthenticationService, SimpleAuthenticationManager>();
            services.AddScoped<ITokenService, JwtHelper>();
            services.AddScoped<IUserService, UserManager>();
            services.AddScoped<IRoleService, RoleManager>();
            services.AddScoped<IDepartmentService, DepartmentManager>();
            services.AddScoped<IStatusService, StatusManager>();
            services.AddScoped<ICompanyObjectiveService, CompanyObjectiveManager>();
            services.AddScoped<IOkrObjectiveService, OkrObjectiveManager>();
            services.AddScoped<IOkrObjectiveTransactionService, OkrObjectiveTransactionManager>();
            services.AddScoped<IKeyResultService, KeyResultManager>();
            services.AddScoped<IKeyResultTransactionService, KeyResultTransactionManager>();
            services.AddScoped<ISuggestionService, SuggestionManager>();

            services.AddAutoMapper(cfg => cfg.AddMaps(typeof(AutoMapperProfile).Assembly));

            // All validators live in this assembly alongside UserLoginViewModelValidator.
            services.AddValidatorsFromAssemblyContaining<UserLoginViewModelValidator>();
            services.AddFluentValidationAutoValidation();

            return services;
        }

        /// <summary>
        /// Binds and validates the JWT configuration, then wires up bearer authentication.
        /// Throws at startup if the configuration is unusable.
        /// </summary>
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            jwtOptions.Validate();

            services.AddSingleton(jwtOptions);

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = true,
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidAudience = jwtOptions.ValidAudienceUrl,
                    ValidIssuer = jwtOptions.ValidIssuerUrl,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),

                    // No leeway: an expired token is expired.
                    ClockSkew = TimeSpan.Zero,

                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.Name
                };
            });

            return services;
        }
    }
}
