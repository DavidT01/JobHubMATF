using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Profile.API.Data;
using Profile.API.Data.Outbox;
using Profile.API.Features.Events;

namespace Profile.API.Features.CandidateProfiles.Commands.UpdateCandidate
{
    public class UpdateCandidateProfileCommandHandler(IProfileContext context, IMapper mapper, ILogger<UpdateCandidateProfileCommandHandler> logger) : IRequestHandler<UpdateCandidateProfileCommand, bool>
    {
        public async Task<bool> Handle(UpdateCandidateProfileCommand request, CancellationToken cancellationToken)
        {
            var entity = await context.CandidateProfiles
                .Include(p => p.Education)
                .Include(p => p.Experience)
                .Include(p => p.Projects)
                .Include(p => p.Languages)
                .FirstOrDefaultAsync(p => p.Id == request.Id && p.UserId == request.UserId, cancellationToken);

            if(entity == null)
            {
                logger.LogWarning("Candidate profile {ProfileId} not found.", request.Id);
                return false;
            }

            mapper.Map(request, entity);
            ReplaceCollection(entity.Education, request.Education, context.Education);
            ReplaceCollection(entity.Experience, request.Experience, context.Experience);
            ReplaceCollection(entity.Projects, request.Projects, context.Projects);
            ReplaceCollection(entity.Languages, request.Languages, context.Languages);

            entity.ModifiedAt = DateTime.UtcNow;
            context.OutboxMessages.Add(OutboxMessage.Create(CandidateProfileLifecycleEvent.Updated(entity)));

            await context.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Successfully updated candidate profile {ProfileId}", request.Id);

            return true;
        }

        private void ReplaceCollection<TEntity, TDto>(
            ICollection<TEntity> existing,
            IEnumerable<TDto> requested,
            DbSet<TEntity> dbSet)
            where TEntity : class
        {
            dbSet.RemoveRange(existing);
            existing.Clear();

            var replacements = mapper.Map<List<TEntity>>(requested);
            dbSet.AddRange(replacements);
            foreach (var replacement in replacements)
                existing.Add(replacement);
        }
    }
}
