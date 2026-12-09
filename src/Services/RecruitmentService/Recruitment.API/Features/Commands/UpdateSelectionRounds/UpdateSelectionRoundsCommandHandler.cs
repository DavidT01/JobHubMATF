using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Recruitment.API.Data;
using Recruitment.API.Entities;
using Recruitment.API.Exceptions;

namespace Recruitment.API.Features.Commands.UpdateSelectionRounds
{
    public class UpdateSelectionRoundsCommandHandler(RecruitmentContext context, IMapper mapper, ILogger<UpdateSelectionRoundsCommandHandler> logger) : IRequestHandler<UpdateSelectionRoundsCommand, bool>
    {
        public async Task<bool> Handle(UpdateSelectionRoundsCommand request, CancellationToken cancellationToken)
        {
            var process = await context.Processes
                .Include(p => p.Rounds)
                .FirstOrDefaultAsync(p => p.Id == request.ProcessId, cancellationToken);

            if (process == null)
            {
                logger.LogWarning("Recruitment process {ProcessId} was not found while updating selection rounds.", request.ProcessId);
                throw new RecruitmentNotFoundException($"Recruitment process {request.ProcessId} was not found.");
            }

            var requestIds = request.Rounds.Where(r => r.Id.HasValue).Select(r => r.Id!.Value).ToList();
            if (requestIds.Distinct().Count() != requestIds.Count)
            {
                throw new RecruitmentConflictException("Selection round identifiers must be unique.");
            }

            if (requestIds.Any(id => process.Rounds.All(round => round.Id != id)))
            {
                throw new RecruitmentConflictException("A selection round from another recruitment process cannot be updated.");
            }

            var hasProgress = await context.Progresses
                .AnyAsync(progress => progress.RecruitmentProcessId == process.Id, cancellationToken);
            var hasInterviews = await context.InterviewSchedules
                .AnyAsync(schedule => schedule.SelectionRound!.RecruitmentProcessId == process.Id, cancellationToken);

            var existingIds = process.Rounds.Select(round => round.Id).ToHashSet();
            var removedRound = process.Rounds.Any(round => !requestIds.Contains(round.Id));
            var addedRound = request.Rounds.Any(round => !round.Id.HasValue);
            var reorderedRound = request.Rounds
                .Where(round => round.Id.HasValue)
                .Any(round =>
                {
                    var existing = process.Rounds.SingleOrDefault(item => item.Id == round.Id);
                    return existing is not null && existing.Index != round.OrderIndex;
                });

            var changesStructure = removedRound || addedRound || reorderedRound;
            if (changesStructure && (process.Active || hasProgress || hasInterviews))
            {
                throw new RecruitmentConflictException(
                    "Selection round structure cannot be changed after the process is activated or used.");
            }

            var toRemove = process.Rounds.Where(r => !requestIds.Contains(r.Id)).ToList();
            context.Rounds.RemoveRange(toRemove);

            foreach(var round in request.Rounds)
            {
                if(round.Id.HasValue)
                {
                    var existing = process.Rounds.FirstOrDefault(r => r.Id == round.Id.Value);
                    if(existing != null)
                    {
                        mapper.Map(round, existing);
                        existing.ModifiedAt = DateTime.UtcNow;
                    }
                }
                else
                {
                    var newRound = mapper.Map<SelectionRound>(round);
                    newRound.Id = Guid.NewGuid();
                    newRound.RecruitmentProcessId = process.Id;
                    newRound.CreatedAt = DateTime.UtcNow;
                    context.Rounds.Add(newRound);
                }
            }

            await context.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Successfully updated selection rounds for recruitment process {ProcessId}", process.Id);
            return true;
        }
    }
}
