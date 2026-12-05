namespace JobHub.Messaging.Contracts.ProfileProvisioning;

public sealed record ProfileProvisioningRequested(
    Guid CommandId,
    string EventType,
    int SchemaVersion,
    string UserId,
    string AccountType,
    string Email,
    string FirstName,
    string? LastName,
    DateTimeOffset OccurredAtUtc)
{
    public const string RoutingKey = "profile.provision.requested.v1";
    public const int CurrentSchemaVersion = 1;
}
