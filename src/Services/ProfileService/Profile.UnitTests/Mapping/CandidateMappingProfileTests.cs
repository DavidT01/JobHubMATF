using FluentAssertions;
using JobHub.Grpc.Contracts.Profile;
using Profile.API.DTOs;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Mapping;

public class CandidateMappingProfileTests
{
    [Fact]
    public void MapCandidateProfileDto_WithoutPhoneNumber_LeavesGrpcFieldUnset()
    {
        var response = TestHelpers.CreateMapper().Map<CandidateProfileResponse>(new CandidateProfileDto());

        response.HasPhoneNumber.Should().BeFalse();
    }
}
