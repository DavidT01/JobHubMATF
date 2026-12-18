using System.Text;
using RabbitMQ.Client;

namespace ApplicationService.Infrastructure.Messaging;

public sealed class RecruitmentStatusMessagingOptions
{
    public const string SectionName = "RecruitmentStatus";

    public bool Enabled { get; set; }
    public string? ConnectionUri { get; set; }
    public bool AllowInsecureAmqp { get; set; }
    public string Exchange { get; set; } = "jobhub.recruitment.v1";
    public string Queue { get; set; } = "application.recruitment-status";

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
                "RecruitmentStatus:ConnectionUri must include credentials and use AMQPS (AMQP allowed only on loopback unless AllowInsecureAmqp is true).");
        }

        if (string.IsNullOrWhiteSpace(Exchange)
            || Encoding.UTF8.GetByteCount(Exchange) > 255
            || Exchange.StartsWith("amq.", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "RecruitmentStatus:Exchange must be a non-reserved exchange name.");
        }

        if (string.IsNullOrWhiteSpace(Queue)
            || Encoding.UTF8.GetByteCount(Queue) > 255)
        {
            throw new InvalidOperationException(
                "RecruitmentStatus:Queue must be a non-empty queue name.");
        }

        return new ConnectionFactory
        {
            Uri = uri,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(10),
            ClientProvidedName = "jobhub-application-recruitment-status"
        };
    }
}
