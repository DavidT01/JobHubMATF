using System.Text.Json;
using ApplicationService.Application.Events;
using ApplicationService.Domain.Enums;
using ApplicationService.Persistence.Data;
using ApplicationService.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ApplicationService.Infrastructure.Messaging;

public sealed class RabbitRecruitmentStatusConsumer(
    IConnectionFactory connectionFactory,
    RecruitmentStatusMessagingOptions options,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<RabbitRecruitmentStatusConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
                logger.LogWarning(exception,
                    "Recruitment status consumer disconnected; retrying.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task RunSessionAsync(CancellationToken stoppingToken)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.BasicQosAsync(0, 10, false, stoppingToken);
        await channel.ExchangeDeclareAsync(options.Exchange, ExchangeType.Topic, durable: true,
            autoDelete: false, arguments: null, passive: false, noWait: false,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(options.Queue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, passive: false, noWait: false,
            cancellationToken: stoppingToken);

        foreach (var routingKey in new[] { "candidate.rejected.v1", "candidate.hired.v1" })
        {
            await channel.QueueBindAsync(options.Queue, options.Exchange, routingKey,
                arguments: null, noWait: false, cancellationToken: stoppingToken);
        }

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                await HandleMessageAsync(args, stoppingToken);
                await channel.BasicAckAsync(args.DeliveryTag, false, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception,
                    "Failed to process recruitment status event {RoutingKey}.",
                    args.RoutingKey);
                await channel.BasicNackAsync(args.DeliveryTag, false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(options.Queue, autoAck: false, consumer, stoppingToken);

        logger.LogInformation(
            "Application service listening for recruitment decisions on {Queue}.",
            options.Queue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(
        BasicDeliverEventArgs args,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<RecruitmentDecisionPayload>(
            args.Body.Span,
            JsonOptions);
        if (payload?.ApplicationId is not Guid applicationId || applicationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Recruitment decision payload does not contain a valid application identifier.");
        }

        using var scope = scopeFactory.CreateScope();
        await using var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var application = await db.JobApplications
            .SingleOrDefaultAsync(item => item.Id == applicationId, cancellationToken);
        if (application is null)
        {
            logger.LogWarning(
                "Recruitment decision references unknown application {ApplicationId}.",
                applicationId);
            return;
        }

        var targetStatus = args.RoutingKey == "candidate.hired.v1"
            ? ApplicationStatus.Accepted
            : ApplicationStatus.Rejected;
        if (application.Status == targetStatus)
        {
            return;
        }

        var previousStatus = application.Status;
        application.ChangeStatus(targetStatus, timeProvider.GetUtcNow());
        db.OutboxMessages.Add(
            OutboxMessage.Create(ApplicationLifecycleEvent.StatusChanged(
                application,
                previousStatus)));
        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed record RecruitmentDecisionPayload(Guid? ApplicationId);
}
