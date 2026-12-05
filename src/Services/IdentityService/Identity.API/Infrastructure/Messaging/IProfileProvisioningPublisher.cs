using Identity.API.Data.Outbox;

namespace Identity.API.Infrastructure.Messaging;

public interface IProfileProvisioningPublisher
{
    Task PublishAsync(ProfileProvisioningOutboxMessage message, CancellationToken cancellationToken);
}
