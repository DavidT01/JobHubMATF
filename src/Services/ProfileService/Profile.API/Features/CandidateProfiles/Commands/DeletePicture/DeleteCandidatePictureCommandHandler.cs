using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CandidateProfiles.Commands.DeletePicture
{
    public class DeleteCandidatePictureCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<DeleteCandidatePictureCommandHandler> logger) : IRequestHandler<DeleteCandidatePictureCommand, bool>
    {
        public async Task<bool> Handle(DeleteCandidatePictureCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CandidateProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Candidate profile {Id} not found.", request.Id);
                return false;
            }

            var pictureUrl = profile.PictureUrl;
            profile.PictureUrl = null;
            profile.ModifiedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            ImageStorage.DeleteFile(environment, ImageStorage.PicturesFolder, pictureUrl);
            logger.LogInformation("Deleted picture for candidate {Id}", profile.Id);

            return true;
        }
    }
}
