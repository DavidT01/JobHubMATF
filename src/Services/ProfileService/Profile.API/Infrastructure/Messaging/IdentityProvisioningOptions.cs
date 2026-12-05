using System.Text;
using RabbitMQ.Client;

namespace Profile.API.Infrastructure.Messaging;

public sealed class IdentityProvisioningOptions
{
    public bool Enabled { get; set; }
    public string? ConnectionUri { get; set; }
    public bool AllowInsecureAmqp { get; set; }
    public string IdentityExchange { get; set; } = "jobhub.identity.v1";
    public string ProvisioningQueue { get; set; } = "profile.identity-provisioning";

    public IConnectionFactory CreateConnectionFactory()
    {
        if (!Uri.TryCreate(ConnectionUri, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("amqp" or "amqps")
            || string.IsNullOrEmpty(uri.Host)
            || string.IsNullOrWhiteSpace(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || (uri.Scheme == "amqp" && !uri.IsLoopback && !AllowInsecureAmqp))
        {
            throw new InvalidOperationException(
                "IdentityProvisioning:ConnectionUri must include credentials and use AMQPS (AMQP on non-loopback hosts requires AllowInsecureAmqp).");
        }

        if (string.IsNullOrWhiteSpace(IdentityExchange)
            || Encoding.UTF8.GetByteCount(IdentityExchange) > 255
            || IdentityExchange.StartsWith("amq.", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(ProvisioningQueue))
        {
            throw new InvalidOperationException("IdentityProvisioning exchange and queue names must be valid.");
        }

        return new ConnectionFactory
        {
            Uri = uri,
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(10),
            ClientProvidedName = "jobhub-profile-identity-provisioning"
        };
    }
}
