using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Recruitment.API.Data;
using Recruitment.API.DTOs;
using Recruitment.API.Exceptions;
using Recruitment.API.Infrastructure;

namespace Recruitment.API.Features.Commands.ActivateRecruitmentProcess;

public sealed class ActivateRecruitmentProcessCommandHandler(
    RecruitmentContext context,
    IMapper mapper,
    ICatalogJobReader catalogJobReader,
    ILogger<ActivateRecruitmentProcessCommandHandler> logger)
    : IRequestHandler<ActivateRecruitmentProcessCommand, RecruitmentProcessDto>
{
    public async Task<RecruitmentProcessDto> Handle(
        ActivateRecruitmentProcessCommand request,
        CancellationToken cancellationToken)
    {
        var process = await context.Processes
            .Include(item => item.Rounds)
            .SingleOrDefaultAsync(item => item.Id == request.ProcessId, cancellationToken)
            ?? throw new RecruitmentNotFoundException($"Recruitment process {request.ProcessId} was not found.");

        if (!process.Rounds.Any())
        {
            throw new RecruitmentConflictException("A recruitment process must contain at least one round before activation.");
        }

        var job = await catalogJobReader.GetJobAsync(process.JobId, cancellationToken)
            ?? throw new RecruitmentNotFoundException($"Job {process.JobId} was not found.");

        if (!job.IsActive)
        {
            throw new RecruitmentConflictException("A recruitment process cannot be activated for an inactive job.");
        }

        if (process.CompanyId != job.CompanyId)
        {
            throw new RecruitmentConflictException("The recruitment process is not linked to the owning company.");
        }

        process.Active = true;
        process.ModifiedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Activated recruitment process {ProcessId} for job {JobId}.",
            process.Id,
            process.JobId);

        return mapper.Map<RecruitmentProcessDto>(process);
    }
}
