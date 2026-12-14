using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Data.Outbox;
using Profile.API.Features.Events;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CandidateProfiles.Commands.UploadCv
{
    public class UploadCandidateCvCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<UploadCandidateCvCommandHandler> logger) : IRequestHandler<UploadCandidateCvCommand, string?>
    {
        public async Task<string?> Handle(UploadCandidateCvCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CandidateProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Candidate profile {Id} not found.", request.Id);
                return null;
            }

            var cvsFolder = CvStorage.GetDirectory(environment);
            Directory.CreateDirectory(cvsFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.File.FileName)}";
            var filePath = Path.Combine(cvsFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await request.File.CopyToAsync(fileStream, cancellationToken);
            }

            var oldFileName = CvStorage.GetFileName(profile.CvUrl);
            if(oldFileName != null)
            {
                var oldFilePath = Path.Combine(cvsFolder, oldFileName);

                if (File.Exists(oldFilePath))
                    File.Delete(oldFilePath);
            }

            var fileUrl = $"{CvStorage.CvUrlPrefix}{fileName}";
            profile.CvUrl = fileUrl;
            profile.ModifiedAt = DateTime.UtcNow;
            context.OutboxMessages.Add(OutboxMessage.Create(CandidateProfileLifecycleEvent.CvUploaded(profile)));

            await context.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Saved CV for candidate {Id} at path {Path}", profile.Id, fileUrl);

            return fileUrl;
        }
    }
}
