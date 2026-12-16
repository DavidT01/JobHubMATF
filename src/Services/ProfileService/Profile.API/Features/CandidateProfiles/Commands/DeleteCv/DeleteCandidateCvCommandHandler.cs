using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Data.Outbox;
using Profile.API.Features.Events;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CandidateProfiles.Commands.DeleteCv
{
    public class DeleteCandidateCvCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<DeleteCandidateCvCommandHandler> logger) : IRequestHandler<DeleteCandidateCvCommand, bool>
    {
        public async Task<bool> Handle(DeleteCandidateCvCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CandidateProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Candidate profile {Id} not found.", request.Id);
                return false;
            }

            var cvUrl = profile.CvUrl;
            profile.CvUrl = string.Empty;
            profile.ModifiedAt = DateTime.UtcNow;
            context.OutboxMessages.Add(OutboxMessage.Create(CandidateProfileLifecycleEvent.Updated(profile)));

            await context.SaveChangesAsync(cancellationToken);
            CvStorage.DeleteFile(environment, cvUrl);
            logger.LogInformation("Deleted CV for candidate {Id}", profile.Id);

            return true;
        }
    }
}
