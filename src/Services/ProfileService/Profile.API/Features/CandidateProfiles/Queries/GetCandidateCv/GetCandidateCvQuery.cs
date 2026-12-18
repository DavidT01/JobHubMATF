using MediatR;

namespace Profile.API.Features.CandidateProfiles.Queries.GetCandidateCv;

public record GetCandidateCvQuery(Guid ProfileId) : IRequest<CandidateCvFile?>;

public record CandidateCvFile(string FilePath, string DownloadFileName);
