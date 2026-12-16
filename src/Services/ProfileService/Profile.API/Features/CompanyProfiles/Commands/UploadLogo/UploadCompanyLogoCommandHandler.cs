using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CompanyProfiles.Commands.UploadLogo
{
    public class UploadCompanyLogoCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<UploadCompanyLogoCommandHandler> logger) : IRequestHandler<UploadCompanyLogoCommand, string?>
    {
        public async Task<string?> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CompanyProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Company profile {Id} not found.", request.Id);
                return null;
            }

            var logosFolder = ImageStorage.GetDirectory(environment, ImageStorage.LogosFolder);
            Directory.CreateDirectory(logosFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.File.FileName)}";
            var filePath = Path.Combine(logosFolder, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await request.File.CopyToAsync(fileStream, cancellationToken);
            }

            var previousUrl = profile.LogoUrl;
            var fileUrl = ImageStorage.GetUrl(ImageStorage.LogosFolder, fileName);
            profile.LogoUrl = fileUrl;
            profile.ModifiedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            ImageStorage.DeleteFile(environment, ImageStorage.LogosFolder, previousUrl);
            logger.LogInformation("Saved Logo for company {Id} at path {Path}", profile.Id, fileUrl);

            return fileUrl;
        }
    }
}
