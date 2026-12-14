using ApplicationService.Application.Exceptions;
using ApplicationService.Application.Profiles;

namespace ApplicationService.Infrastructure.Profiles;

public sealed class ProfileCvLinkResolver(IConfiguration configuration) : ICvLinkResolver
{
    public string Resolve(Guid candidateProfileId)
    {
        if (candidateProfileId == Guid.Empty)
        {
            throw new DependencyUnavailableException("Profile");
        }

        var baseUrl = configuration["Services:ProfilePublicBaseUrl"];
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new InvalidOperationException("Services:ProfilePublicBaseUrl must be a public HTTP(S) base URL.");
        }

        // CVs are private: point to Profile's authorized download endpoint, never to a stored file path.
        var root = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
        return new Uri(root, $"api/candidate-profiles/{candidateProfileId}/cv").AbsoluteUri;
    }
}
