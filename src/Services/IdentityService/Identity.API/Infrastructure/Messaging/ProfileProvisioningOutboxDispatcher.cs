using Identity.API.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningOutboxDispatcher(
    AppDbContext db,
    IProfileProvisioningPublisher publisher,
    TimeProvider clock,
    ILogger<ProfileProvisioningOutboxDispatcher> logger)
{
    public async Task<bool> DispatchOneAsync(CancellationToken cancellationToken)
    {
        var message = await db.ProfileProvisioningOutbox
            .Where(item => item.PublishedAtUtc == null && item.NextAttemptAtUtc <= clock.GetUtcNow().UtcDateTime)
            .OrderBy(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (message is null) return false;

        try
        {
            await publisher.PublishAsync(message, cancellationToken);
            message.MarkPublished(clock.GetUtcNow());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var backoffSeconds = Math.Min(300, 5 * Math.Pow(2, Math.Min(message.Attempts, 6)));
            message.RecordFailure(clock.GetUtcNow().AddSeconds(backoffSeconds));
            logger.LogError(exception,
                "Failed to publish profile provisioning command {CommandId}; retry {Attempt} scheduled at {RetryAt}.",
                message.Id, message.Attempts, message.NextAttemptAtUtc);
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
