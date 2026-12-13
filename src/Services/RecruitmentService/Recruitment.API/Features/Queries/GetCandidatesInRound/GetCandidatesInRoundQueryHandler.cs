using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Recruitment.API.Data;
using Recruitment.API.DTOs;
using Recruitment.API.Enums;
using Recruitment.API.Infrastructure;
using Grpc.Core;

namespace Recruitment.API.Features.Queries.GetCandidatesInRound;

public class GetCandidatesInRoundQueryHandler(
    RecruitmentContext context,
    IMapper mapper,
    IProfileServiceClient profileServiceClient,
    ILogger<GetCandidatesInRoundQueryHandler> logger)
    : IRequestHandler<GetCandidatesInRoundQuery, List<CandidateProgressDto>>
{
    public async Task<List<CandidateProgressDto>> Handle(GetCandidatesInRoundQuery request, CancellationToken cancellationToken)
    {
        var candidates = await context.Progresses
            .Where(progress => progress.CurrentSelectionRoundId == request.SelectionRoundId
                && progress.Status == CandidateProgressStatus.InProgress)
            .OrderBy(progress => progress.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<CandidateProgressDto>(candidates.Count);
        foreach (var candidate in candidates)
        {
            var dto = mapper.Map<CandidateProgressDto>(candidate);
            try
            {
                var profile = await profileServiceClient.GetCandidateProfileAsync(
                    candidate.CandidateProfileId,
                    cancellationToken);
                dto.CandidateUserId = string.IsNullOrWhiteSpace(profile.UserId)
                    ? null
                    : profile.UserId;
                var candidateName = string.Join(" ",
                    new[] { profile.FirstName, profile.LastName }
                        .Where(name => !string.IsNullOrWhiteSpace(name)));
                dto.CandidateName = string.IsNullOrWhiteSpace(candidateName)
                    ? "Candidate"
                    : candidateName;
            }
            catch (RpcException exception)
            {
                dto.CandidateName = "Candidate";
                logger.LogWarning(
                    exception,
                    "Could not load candidate profile {CandidateProfileId} for round {SelectionRoundId}.",
                    candidate.CandidateProfileId,
                    request.SelectionRoundId);
            }

            result.Add(dto);
        }

        logger.LogInformation("Retrieved {CandidateCount} candidates for selection round {SelectionRoundId}", result.Count, request.SelectionRoundId);
        return result;
    }
}
