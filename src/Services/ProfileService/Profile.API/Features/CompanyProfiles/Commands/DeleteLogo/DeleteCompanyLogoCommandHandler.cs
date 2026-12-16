using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CompanyProfiles.Commands.DeleteLogo
{
    public class DeleteCompanyLogoCommandHandler(IProfileContext context, IWebHostEnvironment environment, ILogger<DeleteCompanyLogoCommandHandler> logger) : IRequestHandler<DeleteCompanyLogoCommand, bool>
    {
        public async Task<bool> Handle(DeleteCompanyLogoCommand request, CancellationToken cancellationToken)
        {
            var profile = await context.CompanyProfiles.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (profile == null)
            {
                logger.LogWarning("Company profile {Id} not found.", request.Id);
                return false;
            }

            var logoUrl = profile.LogoUrl;
            profile.LogoUrl = null;
            profile.ModifiedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
            ImageStorage.DeleteFile(environment, ImageStorage.LogosFolder, logoUrl);
            logger.LogInformation("Deleted logo for company {Id}", profile.Id);

            return true;
        }
    }
}
