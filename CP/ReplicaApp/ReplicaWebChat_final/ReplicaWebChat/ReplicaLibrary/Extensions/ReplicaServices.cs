using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.Options;
using ReplicaLibrary.Services.Implementations.DbServices;
using ReplicaLibrary.Services.Implementations.HelperServices;
using ReplicaLibrary.Services.Implementations.IdentificationServices;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;
using ReplicaLibrary.Services.Interfaces.IdentificationInterfaces;

namespace ReplicaLibrary.Extensions
{
    public static class ReplicaServices
    {
        public static IServiceCollection AddReplicaServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration
                .GetConnectionString("ReplicaDBConnectionString")
                    ?? throw new InvalidOperationException("Connection string 'ReplicaDBConnectionString' not found");

            services.AddDbContext<ReplicaDbContext>(options =>
                options.UseMySQL(connectionString));

            var smtp = configuration.GetSection("SMTP");
            services.Configure<SmtpOptions>(smtp);

            services.AddMemoryCache();

            services.AddScoped<IUserService, UserService>();

            services.AddScoped<IChatService, ChatService>();
            services.AddScoped<IGroupService, GroupService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IConversationService, ConversationService>();
            services.AddScoped<IInterlocutorService, InterlocutorService>();

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICodeService, CodeService>();
            services.AddScoped<IRegistrationService, RegistrationService>();
            services.AddScoped<IVerificationService, VerificationService>();

            services.AddScoped<IDataHasher, DataHasher>();
            services.AddScoped<ILogService, LogService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IDataValidator, DataValidator>();

            return services;
        }
    }
}
