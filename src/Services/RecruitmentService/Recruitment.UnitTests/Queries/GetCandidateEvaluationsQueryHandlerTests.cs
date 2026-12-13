using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Recruitment.API.Entities;
using Recruitment.API.Features.Queries.GetCandidateEvaluations;
using Recruitment.UnitTests.Common;

namespace Recruitment.UnitTests.Queries
{
    public class GetCandidateEvaluationsQueryHandlerTests
    {
        [Fact]
        public async Task Handle_NoEvaluations_ReturnsEmptyList()
        {
            using var context = TestHelpers.CreateDbContext();
            var mapper = TestHelpers.CreateMapper();
            var handler = new GetCandidateEvaluationsQueryHandler(context, mapper, NullLogger<GetCandidateEvaluationsQueryHandler>.Instance);

            var result = await handler.Handle(
                new GetCandidateEvaluationsQuery(Guid.NewGuid(), Guid.NewGuid()),
                CancellationToken.None);

            result.Should().BeEmpty();
        }

        [Fact]
        public async Task Handle_EvaluationsExist_ReturnsOnlyMatchingCandidateAndRound()
        {
            using var context = TestHelpers.CreateDbContext();
            var mapper = TestHelpers.CreateMapper();
            var candidateId = Guid.NewGuid();
            var matchingRoundId = Guid.NewGuid();
            context.Evaluations.AddRange(
                new CandidateEvaluation { CandidateProfileId = candidateId, SelectionRoundId = matchingRoundId, Score = 7 },
                new CandidateEvaluation { CandidateProfileId = candidateId, SelectionRoundId = Guid.NewGuid(), Score = 9 },
                new CandidateEvaluation { CandidateProfileId = Guid.NewGuid(), SelectionRoundId = Guid.NewGuid(), Score = 5 });
            await context.SaveChangesAsync();

            var handler = new GetCandidateEvaluationsQueryHandler(context, mapper, NullLogger<GetCandidateEvaluationsQueryHandler>.Instance);

            var result = await handler.Handle(
                new GetCandidateEvaluationsQuery(candidateId, matchingRoundId),
                CancellationToken.None);

            result.Should().ContainSingle();
            result.Should().OnlyContain(e =>
                e.CandidateProfileId == candidateId &&
                e.SelectionRoundId == matchingRoundId);
        }
    }
}
