using RabbitMQ.Client;

namespace Identity.API.Infrastructure.Messaging;

public static class ProfileProvisioningRegistration
{
    public static IServiceCollection AddProfileProvisioning(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = configuration.GetSection("ProfileProvisioning").Get<ProfileProvisioningOptions>()
            ?? new ProfileProvisioningOptions();
        services.AddSingleton(options);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ProfileProvisioningCompletionHandler>();

        if (!options.Enabled && !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("Profile provisioning must be enabled outside the Testing environment.");
        }
        if (!options.Enabled) return services;

        var factory = options.CreateConnectionFactory();
        services.AddSingleton<IConnectionFactory>(factory);
        services.AddSingleton<IProfileProvisioningPublisher, ProfileProvisioningRabbitPublisher>();
        services.AddScoped<ProfileProvisioningOutboxDispatcher>();

        if (!environment.IsEnvironment("Testing"))
        {
            services.AddHostedService<ProfileProvisioningOutboxWorker>();
            services.AddHostedService<ProfileProvisioningCompletionConsumer>();
        }

        return services;
    }
}
