using OkrManagement.Business.Abstract;

namespace OkrManagement.Api.Services.Email
{
    public static class EmailServiceRegistration
    {
        /// <summary>Picks the sender named by <c>Email:Provider</c>.</summary>
        public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection(EmailOptions.SectionName);
            services.Configure<EmailOptions>(section);

            var options = section.Get<EmailOptions>() ?? new EmailOptions();

            switch (options.Provider.Trim().ToLowerInvariant())
            {
                case "brevo":
                    Require(options.Brevo.ApiKey, "Email:Brevo:ApiKey");
                    Require(options.From, "Email:From");
                    services.AddHttpClient<IEmailSender, BrevoEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
                    break;

                case "resend":
                    Require(options.Resend.ApiKey, "Email:Resend:ApiKey");
                    Require(options.From, "Email:From");
                    services.AddHttpClient<IEmailSender, ResendEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
                    break;

                case "smtp":
                    Require(options.Smtp.Host, "Email:Smtp:Host");
                    Require(options.From, "Email:From");
                    services.AddScoped<IEmailSender, SmtpEmailSender>();
                    break;

                case "":
                    services.AddSingleton<IEmailSender, UnconfiguredEmailSender>();
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Email:Provider '{options.Provider}' is not known. Use Brevo, Resend, Smtp, or leave it empty.");
            }

            return services;
        }

        private static void Require(string value, string key)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"{key} is required for the configured e-mail provider.");
            }
        }
    }
}
