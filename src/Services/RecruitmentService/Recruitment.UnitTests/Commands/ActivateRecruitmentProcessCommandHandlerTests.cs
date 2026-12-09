using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Recruitment.API.Entities;
using Recruitment.API.Exceptions;
using Recruitment.API.Features.Commands.ActivateRecruitmentProcess;
using Recruitment.API.Infrastructure;
using Recruitment.UnitTests.Common;

namespace Recruitment.UnitTests.Commands;

public sealed class ActivateRecruitmentProcessCommandHandlerTests
{
    private static readonly string JobId = "0123456789abcdef01234567";

    [Fact]
    public async Task Handle_ActiveJobWithRounds_ActivatesProcess()
    {
        using var context = TestHelpers.CreateDbContext();
        var process = new RecruitmentProcess
        {
            CompanyId = Guid.NewGuid(),
            JobId = JobId
        };
        process.Rounds.Add(new SelectionRound
        {
            RecruitmentProcessId = process.Id,
            Title = "Screening",
            Index = 0
        });
        context.Processes.Add(process);
        await context.SaveChangesAsync();

        var catalog = new Mock<ICatalogJobReader>();
        catalog.Setup(client => client.GetJobAsync(JobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogJobReference(JobId, process.CompanyId, true));

        var handler = new ActivateRecruitmentProcessCommandHandler(
            context,
            TestHelpers.CreateMapper(),
            catalog.Object,
            NullLogger<ActivateRecruitmentProcessCommandHandler>.Instance);

        var result = await handler.Handle(
            new ActivateRecruitmentProcessCommand(process.Id),
            CancellationToken.None);

        result.IsActive.Should().BeTrue();
        var saved = await context.Processes.FindAsync(process.Id);
        saved!.Active.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_NoRounds_RejectsActivation()
    {
        using var context = TestHelpers.CreateDbContext();
        var process = new RecruitmentProcess
        {
            CompanyId = Guid.NewGuid(),
            JobId = JobId
        };
        context.Processes.Add(process);
        await context.SaveChangesAsync();

        var handler = new ActivateRecruitmentProcessCommandHandler(
            context,
            TestHelpers.CreateMapper(),
            Mock.Of<ICatalogJobReader>(),
            NullLogger<ActivateRecruitmentProcessCommandHandler>.Instance);

        var act = () => handler.Handle(
            new ActivateRecruitmentProcessCommand(process.Id),
            CancellationToken.None);

        await act.Should().ThrowAsync<RecruitmentConflictException>();
    }

    [Fact]
    public async Task Handle_InactiveJob_RejectsActivation()
    {
        using var context = TestHelpers.CreateDbContext();
        var process = new RecruitmentProcess
        {
            CompanyId = Guid.NewGuid(),
            JobId = JobId
        };
        process.Rounds.Add(new SelectionRound
        {
            RecruitmentProcessId = process.Id,
            Title = "Screening",
            Index = 0
        });
        context.Processes.Add(process);
        await context.SaveChangesAsync();

        var catalog = new Mock<ICatalogJobReader>();
        catalog.Setup(client => client.GetJobAsync(JobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogJobReference(JobId, process.CompanyId, false));

        var handler = new ActivateRecruitmentProcessCommandHandler(
            context,
            TestHelpers.CreateMapper(),
            catalog.Object,
            NullLogger<ActivateRecruitmentProcessCommandHandler>.Instance);

        var act = () => handler.Handle(
            new ActivateRecruitmentProcessCommand(process.Id),
            CancellationToken.None);

        await act.Should().ThrowAsync<RecruitmentConflictException>();
    }
}
