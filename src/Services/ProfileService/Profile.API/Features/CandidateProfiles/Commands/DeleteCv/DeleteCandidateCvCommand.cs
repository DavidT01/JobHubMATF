using MediatR;

namespace Profile.API.Features.CandidateProfiles.Commands.DeleteCv
{
    public record DeleteCandidateCvCommand(Guid Id) : IRequest<bool>;
}
