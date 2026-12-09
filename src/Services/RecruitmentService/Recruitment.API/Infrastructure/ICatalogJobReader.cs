namespace Recruitment.API.Infrastructure;

public interface ICatalogJobReader
{
    Task<CatalogJobReference?> GetJobAsync(string jobId, CancellationToken cancellationToken);
}

public sealed record CatalogJobReference(string JobId, Guid CompanyId, bool IsActive);
