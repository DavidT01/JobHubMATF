using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Recruitment.API.Data;
using Recruitment.API.DTOs;
using Recruitment.API.Exceptions;
using Recruitment.API.Enums;
using Recruitment.API.Features.Events;
using Recruitment.API.Infrastructure;

namespace Recruitment.API.Features.Commands.AdvanceCandidate
{
    public class AdvanceCandidateCommandHandler(RecruitmentContext context, IMapper mapper, IProfileServiceClient profileServiceClient, ILogger<AdvanceCandidateCommandHandler> logger)
        : IRequestHandler<AdvanceCandidateCommand, CandidateProgressDto>
    {
        private readonly RecruitmentContext _context = context;
        private readonly IMapper _mapper = mapper;
        private readonly IProfileServiceClient _profileServiceClient = profileServiceClient;

        public async Task<CandidateProgressDto> Handle(AdvanceCandidateCommand request, CancellationToken cancellationToken)
        {
            var process = await _context.Processes
                .Include(p => p.Rounds)
                .FirstOrDefaultAsync(p => p.Id == request.RecruitmentProcessId, cancellationToken);
            if (process is null)
            {
                logger.LogWarning("Recruitment process {RecruitmentProcessId} not found.", request.RecruitmentProcessId);
                throw new RecruitmentValidationException($"Recruitment process {request.RecruitmentProcessId} not found");
            }

            if (!process.Active)
            {
                throw new RecruitmentConflictException(
                    $"Recruitment process {request.RecruitmentProcessId} is not active.");
            }

            if (!await _profileServiceClient.ValidateCandidateProfileAsync(request.CandidateProfileId, cancellationToken))
            {
                logger.LogWarning("Candidate profile {CandidateProfileId} not found while advancing candidate.", request.CandidateProfileId);
                throw new RecruitmentValidationException($"Candidate profile {request.CandidateProfileId} not found");
            }

            var candidateProfile = await _profileServiceClient.GetCandidateProfileAsync(
                request.CandidateProfileId, cancellationToken);

            var progress = await _context.Progresses
                .FirstOrDefaultAsync(p => p.CandidateProfileId == request.CandidateProfileId && p.RecruitmentProcessId == request.RecruitmentProcessId, cancellationToken);

            if (progress == null)
            {
                throw new RecruitmentValidationException(
                    "Candidate progress for the given process was not found.");
            }

            if (progress.Status != CandidateProgressStatus.InProgress)
            {
                throw new RecruitmentValidationException(
                    $"Candidate process is not InProgress. Current status: {progress.Status}");
            }

            if (!process.Rounds.Any())
            {
                throw new RecruitmentConflictException(
                    $"Recruitment process {process.Id} has no selection rounds.");
            }

            var currentRound = process.Rounds
                .FirstOrDefault(round => round.Id == progress.CurrentSelectionRoundId);
            if (currentRound is null)
            {
                throw new RecruitmentValidationException(
                    "Candidate is not assigned to a round in this recruitment process.");
            }

            var nextRound = process.Rounds
                .Where(round => round.Index > currentRound.Index)
                .OrderBy(round => round.Index)
                .FirstOrDefault();

            if (nextRound is not null)
            {
                progress.CurrentSelectionRoundId = nextRound.Id;
                progress.ModifiedAt = DateTime.UtcNow;
                _context.Progresses.Update(progress);
                _context.OutboxMessages.Add(Data.Outbox.OutboxMessage.Create(
                    CandidateProgressLifecycleEvent.RoundAdvanced(
                        progress, process.JobId, candidateProfile.UserId)));
            }
            else
            {
                progress.Status = CandidateProgressStatus.Completed;
                progress.ModifiedAt = DateTime.UtcNow;
                _context.Progresses.Update(progress);
            }

            await _context.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Successfully advanced candidate {CandidateProfileId} in process {RecruitmentProcessId} to status {Status}", request.CandidateProfileId, request.RecruitmentProcessId, progress.Status);
            return _mapper.Map<CandidateProgressDto>(progress);
        }
    }
}
