using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Infrastructure;

namespace Profile.API.Features.CandidateProfiles.Queries.GetCandidateCv;

public class GetCandidateCvQueryHandler(
    IProfileContext context,
    IWebHostEnvironment environment,
    ILogger<GetCandidateCvQueryHandler> logger)
    : IRequestHandler<GetCandidateCvQuery, CandidateCvFile?>
{
    public async Task<CandidateCvFile?> Handle(GetCandidateCvQuery request, CancellationToken cancellationToken)
    {
        var cvUrl = await context.CandidateProfiles
            .Where(p => p.Id == request.ProfileId)
            .Select(p => p.CvUrl)
            .FirstOrDefaultAsync(cancellationToken);

        var fileName = CvStorage.GetFileName(cvUrl);
        if (fileName is null)
        {
            logger.LogWarning("Candidate profile {ProfileId} not found or has no CV.", request.ProfileId);
            return null;
        }

        var filePath = Path.Combine(CvStorage.GetDirectory(environment), fileName);
        if (!File.Exists(filePath))
        {
            logger.LogWarning("CV file for candidate profile {ProfileId} is missing from storage.", request.ProfileId);
            return null;
        }

        return new CandidateCvFile(filePath, $"cv{Path.GetExtension(fileName)}");
    }
}
