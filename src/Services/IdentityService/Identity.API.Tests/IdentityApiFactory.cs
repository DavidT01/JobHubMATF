using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Identity.API.Data;
using Identity.API.Infrastructure.Messaging;
using JobHub.Messaging.Contracts.ProfileProvisioning;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Identity.API.Tests;

public class IdentityApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    public async Task MarkProfileReadyAsync(string userId, string accountType)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var commandId = await dbContext.ProfileProvisioningOutbox
            .Where(message => message.UserId == userId)
            .Select(message => message.Id)
            .SingleAsync();
        var handler = scope.ServiceProvider.GetRequiredService<ProfileProvisioningCompletionHandler>();
        var completion = new ProfileProvisioningCompleted(
            Guid.NewGuid(),
            ProfileProvisioningCompleted.RoutingKey,
            ProfileProvisioningCompleted.CurrentSchemaVersion,
            commandId,
            userId,
            accountType,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);
        var payload = JsonSerializer.SerializeToUtf8Bytes(
            completion, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await handler.HandleAsync(payload, CancellationToken.None);
    }
}
