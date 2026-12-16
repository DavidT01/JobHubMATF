using MediatR;

namespace Profile.API.Features.CompanyProfiles.Commands.DeleteLogo
{
    public record DeleteCompanyLogoCommand(Guid Id) : IRequest<bool>;
}
