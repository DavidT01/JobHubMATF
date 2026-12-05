using Identity.API.Data;
using Identity.API.Models;
using JobHub.Messaging.Contracts.ProfileProvisioning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Identity.API.Infrastructure.Messaging;

public sealed class ProfileProvisioningCompletionHandler(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILogger<ProfileProvisioningCompletionHandler> logger)
{
    public async Task HandleAsync(ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var completed = JsonSerializer.Deserialize<ProfileProvisioningCompleted>(
            body.Span, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Profile provisioning completion payload is empty.");
        if (completed.SchemaVersion != ProfileProvisioningCompleted.CurrentSchemaVersion
            || completed.EventType != ProfileProvisioningCompleted.RoutingKey
            || string.IsNullOrWhiteSpace(completed.UserId)
            || completed.EventId == Guid.Empty
            || completed.ProfileId == Guid.Empty
            || completed.CommandId == Guid.Empty)
        {
            throw new InvalidDataException("Profile provisioning completion payload is invalid.");
        }

        var commandExists = await dbContext.ProfileProvisioningOutbox.AnyAsync(
            message => message.Id == completed.CommandId && message.UserId == completed.UserId,
            cancellationToken);
        if (!commandExists)
        {
            logger.LogWarning(
                "Ignoring profile completion for unknown provisioning command {CommandId}.",
                completed.CommandId);
            return;
        }

        var user = await userManager.FindByIdAsync(completed.UserId);
        if (user is null)
        {
            logger.LogWarning("Ignoring profile completion for unknown Identity user {UserId}.", completed.UserId);
            return;
        }

        var expectedRole = completed.AccountType switch
        {
            "Candidate" => AppRoles.Candidate,
            "Employer" => AppRoles.Employer,
            _ => throw new InvalidDataException("Profile provisioning completion has an unsupported account type.")
        };
        var roles = await userManager.GetRolesAsync(user);
        if (!roles.Contains(expectedRole, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Profile completion account type does not match Identity roles for user {completed.UserId}.");
        }

        if (user.ProfileReady) return;
        user.ProfileReady = true;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not mark Identity user {completed.UserId} as profile-ready: " +
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        logger.LogInformation("Profile provisioning completed for Identity user {UserId}.", completed.UserId);
    }
}
