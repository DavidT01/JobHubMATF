using System.Text.Json;
using Identity.API.Models;
using JobHub.Messaging.Contracts.ProfileProvisioning;

namespace Identity.API.Data.Outbox;

public sealed class ProfileProvisioningOutboxMessage
{
    private ProfileProvisioningOutboxMessage() { }

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public string EventType { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime NextAttemptAtUtc { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public int Attempts { get; private set; }

    public static ProfileProvisioningOutboxMessage Create(ApplicationUser user, string accountType)
    {
        var now = DateTime.UtcNow;
        var request = new ProfileProvisioningRequested(
            Guid.NewGuid(),
            ProfileProvisioningRequested.RoutingKey,
            ProfileProvisioningRequested.CurrentSchemaVersion,
            user.Id,
            accountType,
            user.Email!,
            user.FirstName!,
            user.LastName,
            new DateTimeOffset(now));

        return new ProfileProvisioningOutboxMessage
        {
            Id = request.CommandId,
            UserId = user.Id,
            EventType = request.EventType,
            Payload = JsonSerializer.Serialize(request, JsonSerializerOptions.Web),
            CreatedAtUtc = now,
            NextAttemptAtUtc = now
        };
    }

    public void MarkPublished(DateTimeOffset publishedAtUtc) =>
        PublishedAtUtc = publishedAtUtc.UtcDateTime;

    public void RecordFailure(DateTimeOffset retryAtUtc)
    {
        Attempts = checked(Attempts + 1);
        NextAttemptAtUtc = retryAtUtc.UtcDateTime;
    }
}
