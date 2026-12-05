using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using JobHub.Messaging.Contracts.ProfileProvisioning;

namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningCompletionConsumer(
    IConnectionFactory connectionFactory,
    ProfileProvisioningOptions options,
    IServiceScopeFactory scopeFactory,
    ILogger<ProfileProvisioningCompletionConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSessionAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Profile completion consumer disconnected; retrying.");
                try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }

    private async Task RunSessionAsync(CancellationToken stoppingToken)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(options.ProfileExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, arguments: null, passive: false, noWait: false,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(options.CompletionQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, passive: false, noWait: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(options.CompletionQueue, options.ProfileExchange,
            ProfileProvisioningCompleted.RoutingKey, arguments: null, noWait: false,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ProfileProvisioningCompletionHandler>()
                    .HandleAsync(delivery.Body, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Could not apply profile provisioning completion.");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(options.CompletionQueue, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Listening for Profile provisioning completions on {Queue}.", options.CompletionQueue);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
