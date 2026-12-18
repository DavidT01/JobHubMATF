using MediatR;
using Recruitment.API.DTOs;

namespace Recruitment.API.Features.Queries.GetCandidateEvaluations
{
    public class GetCandidateEvaluationsQuery(Guid candidateId, Guid selectionRoundId) : IRequest<List<CandidateEvaluationDto>>
    {
        public Guid CandidateProfileId { get; set; } = candidateId;
        public Guid SelectionRoundId { get; set; } = selectionRoundId;
    }
}
