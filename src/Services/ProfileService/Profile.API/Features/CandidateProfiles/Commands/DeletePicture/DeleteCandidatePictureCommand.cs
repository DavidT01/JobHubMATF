using MediatR;

namespace Profile.API.Features.CandidateProfiles.Commands.DeletePicture
{
    public record DeleteCandidatePictureCommand(Guid Id) : IRequest<bool>;
}
