namespace JobHub.Messaging.Contracts.ProfileProvisioning;

public sealed record ProfileProvisioningCompleted(
    Guid EventId,
    string EventType,
    int SchemaVersion,
    Guid CommandId,
    string UserId,
    string AccountType,
    Guid ProfileId,
    DateTimeOffset OccurredAtUtc)
{
    public const string RoutingKey = "profile.provisioning.completed.v1";
    public const int CurrentSchemaVersion = 1;
}
