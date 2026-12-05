using RabbitMQ.Client;

namespace Profile.API.Infrastructure.Messaging;

public sealed record IdentityProvisioningConnectionFactory(IConnectionFactory Value);
