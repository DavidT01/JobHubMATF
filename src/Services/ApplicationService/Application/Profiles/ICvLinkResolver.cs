namespace ApplicationService.Application.Profiles;

public interface ICvLinkResolver
{
    string Resolve(Guid candidateProfileId);
}
