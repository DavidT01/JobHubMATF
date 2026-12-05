using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Data.Outbox;
using Profile.API.Features.CandidateProfiles.Commands.CreateCandidate;
using Profile.API.Features.CompanyProfiles.Commands.CreateCompany;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using JobHub.Messaging.Contracts.ProfileProvisioning;

namespace Profile.API.Infrastructure.Messaging;

public sealed class IdentityProvisioningConsumer(
    IdentityProvisioningConnectionFactory connectionFactory,
    IdentityProvisioningOptions options,
    IServiceScopeFactory scopeFactory,
    ILogger<IdentityProvisioningConsumer> logger) : BackgroundService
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
                logger.LogError(exception, "Identity provisioning consumer disconnected; retrying.");
                try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }

    private async Task RunSessionAsync(CancellationToken stoppingToken)
    {
        await using var connection = await connectionFactory.Value.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(options.IdentityExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, arguments: null, passive: false, noWait: false,
            cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(options.ProvisioningQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: null, passive: false, noWait: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(options.ProvisioningQueue, options.IdentityExchange,
            ProfileProvisioningRequested.RoutingKey, arguments: null, noWait: false,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await HandleAsync(scope.ServiceProvider, delivery.Body, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Failed to provision profile from Identity command.");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(options.ProvisioningQueue, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Listening for Identity profile provisioning commands on {Queue}.",
            options.ProvisioningQueue);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private static async Task HandleAsync(
        IServiceProvider services,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<ProfileProvisioningRequested>(body.Span, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Profile provisioning request payload is empty.");
        if (request.SchemaVersion != ProfileProvisioningRequested.CurrentSchemaVersion
            || request.EventType != ProfileProvisioningRequested.RoutingKey
            || request.CommandId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.UserId)
            || string.IsNullOrWhiteSpace(request.Email))
        {
            throw new InvalidDataException("Profile provisioning request payload is invalid.");
        }

        var context = services.GetRequiredService<ProfileContext>();
        var sender = services.GetRequiredService<ISender>();
        Guid profileId;

        switch (request.AccountType)
        {
            case "Candidate":
            {
                var existing = await context.CandidateProfiles
                    .SingleOrDefaultAsync(profile => profile.UserId == request.UserId, cancellationToken);
                profileId = existing?.Id ?? await sender.Send(new CreateCandidateProfileCommand
                {
                    UserId = request.UserId,
                    FirstName = request.FirstName,
                    LastName = request.LastName ?? string.Empty,
                    Email = request.Email
                }, cancellationToken);
                break;
            }
            case "Employer":
            {
                var existing = await context.CompanyProfiles
                    .SingleOrDefaultAsync(profile => profile.UserId == request.UserId, cancellationToken);
                profileId = existing?.Id ?? await sender.Send(new CreateCompanyProfileCommand
                {
                    UserId = request.UserId,
                    CompanyName = request.FirstName,
                    ContactEmail = request.Email
                }, cancellationToken);
                break;
            }
            default:
                throw new InvalidDataException($"Unsupported profile account type '{request.AccountType}'.");
        }

        var completion = new ProfileProvisioningCompleted(
            Guid.NewGuid(),
            ProfileProvisioningCompleted.RoutingKey,
            ProfileProvisioningCompleted.CurrentSchemaVersion,
            request.CommandId,
            request.UserId,
            request.AccountType,
            profileId,
            DateTimeOffset.UtcNow);
        context.OutboxMessages.Add(OutboxMessage.Create(completion));
        await context.SaveChangesAsync(cancellationToken);
    }
}
