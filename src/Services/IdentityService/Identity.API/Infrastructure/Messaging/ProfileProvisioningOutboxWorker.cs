namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningOutboxWorker(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<ProfileProvisioningOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(2);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var dispatched = await scope.ServiceProvider
                    .GetRequiredService<ProfileProvisioningOutboxDispatcher>()
                    .DispatchOneAsync(stoppingToken);
                if (dispatched) delay = TimeSpan.Zero;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Profile provisioning outbox iteration failed.");
                delay = TimeSpan.FromSeconds(5);
            }

            try
            {
                await Task.Delay(delay, clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
