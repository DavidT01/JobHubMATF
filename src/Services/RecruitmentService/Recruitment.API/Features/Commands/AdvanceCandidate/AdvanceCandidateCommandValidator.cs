using FluentValidation;

namespace Recruitment.API.Features.Commands.AdvanceCandidate;

public sealed class AdvanceCandidateCommandValidator : AbstractValidator<AdvanceCandidateCommand>
{
    public AdvanceCandidateCommandValidator()
    {
        RuleFor(command => command.CandidateProfileId)
            .NotEmpty()
            .WithMessage("Candidate profile identifier is required.");

        RuleFor(command => command.RecruitmentProcessId)
            .NotEmpty()
            .WithMessage("Recruitment process identifier is required.");
    }
}
