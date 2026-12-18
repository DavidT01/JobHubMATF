using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Recruitment.API.Entities;
using Recruitment.API.Enums;
using Recruitment.API.Features.Queries.GetCandidatesInRound;
using Recruitment.UnitTests.Common;
using Moq;
using Recruitment.API.Infrastructure;
using JobHub.Grpc.Contracts.Profile;

namespace Recruitment.UnitTests.Queries;

public class GetCandidatesInRoundQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsCandidatesInRequestedRoundInCreationOrder()
    {
        using var context = TestHelpers.CreateDbContext();
        var mapper = TestHelpers.CreateMapper();
        var roundId = Guid.NewGuid();
        var otherRoundId = Guid.NewGuid();
        var firstCandidate = Guid.NewGuid();
        var secondCandidate = Guid.NewGuid();

        context.Progresses.AddRange(
            new CandidateProgress
            {
                CandidateProfileId = firstCandidate,
                CurrentSelectionRoundId = roundId,
                CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                Status = CandidateProgressStatus.InProgress
            },
            new CandidateProgress
            {
                CandidateProfileId = secondCandidate,
                CurrentSelectionRoundId = roundId,
                CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                Status = CandidateProgressStatus.Completed
            },
            new CandidateProgress
            {
                CandidateProfileId = Guid.NewGuid(),
                CurrentSelectionRoundId = otherRoundId,
                Status = CandidateProgressStatus.InProgress
            });
        await context.SaveChangesAsync();

        var handler = new GetCandidatesInRoundQueryHandler(
            context,
            mapper,
            CreateProfileClient(),
            NullLogger<GetCandidatesInRoundQueryHandler>.Instance);

        var result = await handler.Handle(new GetCandidatesInRoundQuery(roundId), CancellationToken.None);

        result.Should().HaveCount(1);
        result.Select(candidate => candidate.CandidateProfileId)
            .Should().ContainSingle().Which.Should().Be(firstCandidate);
    }

    private static IProfileServiceClient CreateProfileClient()
    {
        var mock = new Mock<IProfileServiceClient>();
        mock.Setup(client => client.GetCandidateProfileAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CandidateProfileResponse
            {
                UserId = "candidate-user",
                FirstName = "Ada",
                LastName = "Lovelace"
            });
        return mock.Object;
    }
}
