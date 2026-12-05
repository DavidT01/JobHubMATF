namespace Profile.API.Infrastructure.Messaging;

public static class IdentityProvisioningRegistration
{
    public static IServiceCollection AddIdentityProvisioning(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = configuration.GetSection("IdentityProvisioning").Get<IdentityProvisioningOptions>()
            ?? new IdentityProvisioningOptions();
        if (!options.Enabled && !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("Identity profile provisioning must be enabled outside the Testing environment.");
        }
        if (!options.Enabled) return services;
        if (!configuration.GetValue<bool>("Outbox:Enabled"))
        {
            throw new InvalidOperationException("Profile outbox publishing must be enabled for provisioning acknowledgements.");
        }

        var factory = options.CreateConnectionFactory();
        services.AddSingleton(options);
        services.AddSingleton(new IdentityProvisioningConnectionFactory(factory));
        services.AddHostedService<IdentityProvisioningConsumer>();
        return services;
    }
}
