using Grpc.Core;
using JobHub.Grpc.Contracts.Catalog;
using Recruitment.API.Exceptions;

namespace Recruitment.API.Infrastructure;

public sealed class CatalogJobReader(CatalogJobGrpcService.CatalogJobGrpcServiceClient client)
    : ICatalogJobReader
{
    public async Task<CatalogJobReference?> GetJobAsync(string jobId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetJobAsync(
                new GetJobRequest { JobId = jobId },
                cancellationToken: cancellationToken);

            return Guid.TryParse(response.CompanyId, out var companyId)
                ? new CatalogJobReference(response.JobId, companyId, response.IsActive)
                : throw new RecruitmentValidationException("Catalog returned an invalid company reference.");
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
        {
            throw new RecruitmentValidationException("The job identifier is invalid.");
        }
        catch (RpcException exception) when (
            exception.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            throw new RecruitmentDependencyUnavailableException("Catalog");
        }
    }
}
