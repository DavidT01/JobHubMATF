using Catalog.Clients;
using Grpc.Core;
using JobHub.Grpc.Contracts.Profile;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace Catalog.Tests;

public class ProfileApiClientTests
{
    [Fact]
    public async Task GetCompanyProfileIdByUserIdAsync_ForwardsCallerBearerToken()
    {
        Metadata? sent = null;
        var invoker = new Mock<CallInvoker>();
        invoker.Setup(i => i.AsyncUnaryCall(
                It.IsAny<Method<GetProfileByUserIdRequest, ProfileIdentityResponse>>(),
                It.IsAny<string?>(), It.IsAny<CallOptions>(), It.IsAny<GetProfileByUserIdRequest>()))
            .Callback<Method<GetProfileByUserIdRequest, ProfileIdentityResponse>, string?, CallOptions, GetProfileByUserIdRequest>(
                (_, _, options, _) => sent = options.Headers)
            .Returns(new AsyncUnaryCall<ProfileIdentityResponse>(
                Task.FromResult(new ProfileIdentityResponse { ProfileId = "company-1", UserId = "user-1" }),
                Task.FromResult(new Metadata()), () => Status.DefaultSuccess, () => new Metadata(), () => { }));

        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer user-token";
        var client = new ProfileApiClient(
            new CandidateProfileGrpcService.CandidateProfileGrpcServiceClient(invoker.Object),
            new HttpContextAccessor { HttpContext = context });

        var result = await client.GetCompanyProfileIdByUserIdAsync("user-1");

        Assert.Equal("company-1", result);
        Assert.Equal("Bearer user-token", sent?.GetValue("authorization"));
    }
}
