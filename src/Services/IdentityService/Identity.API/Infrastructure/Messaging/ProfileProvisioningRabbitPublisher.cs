using System.Text;
using Identity.API.Data.Outbox;
using RabbitMQ.Client;

namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningRabbitPublisher(
    IConnectionFactory connectionFactory,
    ProfileProvisioningOptions options) : IProfileProvisioningPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private IConnection? connection;
    private IChannel? channel;
    private bool disposed;

    public async Task PublishAsync(
        ProfileProvisioningOutboxMessage message,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        await gate.WaitAsync(timeout.Token);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (connection is null || !connection.IsOpen || channel is null || !channel.IsOpen)
            {
                await ResetAsync();
                connection = await connectionFactory.CreateConnectionAsync(timeout.Token);
                channel = await connection.CreateChannelAsync(new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true), timeout.Token);
                await channel.ExchangeDeclareAsync(options.IdentityExchange, ExchangeType.Topic,
                    durable: true, autoDelete: false, arguments: null, passive: false, noWait: false,
                    cancellationToken: timeout.Token);
            }

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                ContentEncoding = "utf-8",
                MessageId = message.Id.ToString(),
                CorrelationId = message.UserId,
                Type = message.EventType,
                Timestamp = new AmqpTimestamp(new DateTimeOffset(message.CreatedAtUtc).ToUnixTimeSeconds())
            };
            await channel.BasicPublishAsync(options.IdentityExchange, message.EventType, mandatory: true,
                properties, Encoding.UTF8.GetBytes(message.Payload), timeout.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            await ResetAsync();
            throw new TimeoutException("Profile provisioning publish confirmation timed out.", exception);
        }
        catch
        {
            await ResetAsync();
            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task ResetAsync()
    {
        var oldChannel = channel;
        var oldConnection = connection;
        channel = null;
        connection = null;
        if (oldChannel is not null) await oldChannel.DisposeAsync();
        if (oldConnection is not null) await oldConnection.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (disposed) return;
            disposed = true;
            await ResetAsync();
        }
        finally
        {
            gate.Release();
        }
    }
}
