using System.Text;
using RabbitMQ.Client;

namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningOptions
{
    public bool Enabled { get; set; }
    public string? ConnectionUri { get; set; }
    public bool AllowInsecureAmqp { get; set; }
    public string IdentityExchange { get; set; } = "jobhub.identity.v1";
    public string ProfileExchange { get; set; } = "jobhub.profiles.v1";
    public string CompletionQueue { get; set; } = "identity.profile-provisioning";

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
                "ProfileProvisioning:ConnectionUri must include credentials and use AMQPS (AMQP on non-loopback hosts requires AllowInsecureAmqp).");
        }

        ValidateName(IdentityExchange, nameof(IdentityExchange));
        ValidateName(ProfileExchange, nameof(ProfileExchange));
        if (string.IsNullOrWhiteSpace(CompletionQueue))
        {
            throw new InvalidOperationException("ProfileProvisioning:CompletionQueue is required.");
        }

        return new ConnectionFactory
        {
            Uri = uri,
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(10),
            ClientProvidedName = "jobhub-identity-profile-provisioning"
        };
    }

    private static void ValidateName(string name, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(name)
            || Encoding.UTF8.GetByteCount(name) > 255
            || name.StartsWith("amq.", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"ProfileProvisioning:{propertyName} must be a non-reserved name of at most 255 UTF-8 bytes.");
        }
    }
}
