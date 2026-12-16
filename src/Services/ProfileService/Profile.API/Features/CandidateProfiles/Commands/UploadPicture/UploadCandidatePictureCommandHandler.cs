using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CandidateProfiles.Commands.UploadPicture
{
    public class UploadCandidatePictureCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<UploadCandidatePictureCommandHandler> logger) : IRequestHandler<UploadCandidatePictureCommand, string?>
    {
        public async Task<string?> Handle(UploadCandidatePictureCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CandidateProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Candidate profile {Id} not found.", request.Id);
                return null;
            }

            var picturesFolder = ImageStorage.GetDirectory(environment, ImageStorage.PicturesFolder);
            Directory.CreateDirectory(picturesFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.File.FileName)}";
            var filePath = Path.Combine(picturesFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await request.File.CopyToAsync(fileStream, cancellationToken);
            }

            var previousUrl = profile.PictureUrl;
            var fileUrl = ImageStorage.GetUrl(ImageStorage.PicturesFolder, fileName);
            profile.PictureUrl = fileUrl;
            profile.ModifiedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            ImageStorage.DeleteFile(environment, ImageStorage.PicturesFolder, previousUrl);
            logger.LogInformation("Saved picture for candidate {Id} at path {Path}", profile.Id, fileUrl);

            return fileUrl;
        }
    }
}