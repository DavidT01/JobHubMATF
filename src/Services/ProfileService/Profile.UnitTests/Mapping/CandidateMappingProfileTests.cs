using FluentAssertions;
using JobHub.Grpc.Contracts.Profile;
using Profile.API.DTOs;
using Profile.API.Features.CandidateProfiles.Commands.UpdateCandidate;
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

    [Fact]
    public void MapCandidateProfile_WithProject_MapsProjectDto()
    {
        var profile = new Profile.API.Entities.CandidateProfile
        {
            Projects = new List<Profile.API.Entities.Project>
            {
                new()
                {
                    Name = "Portfolio",
                    Description = "Personal website",
                    RepositoryLink = "https://example.com"
                }
            }
        };

        var result = TestHelpers.CreateMapper().Map<CandidateProfileDto>(profile);

        result.Projects.Should().ContainSingle()
            .Which.Description.Should().Be("Personal website");
        result.Projects[0].RepositoryUrl.Should().Be("https://example.com");
    }

    [Fact]
    public void MapUpdateCommand_KeepsStoredFileUrls()
    {
        var profile = new Profile.API.Entities.CandidateProfile
        {
            CvUrl = "/uploads/cvs/own.pdf",
            PictureUrl = "/uploads/pictures/own.png"
        };

        TestHelpers.CreateMapper().Map(new UpdateCandidateProfileCommand { FirstName = "Ana" }, profile);

        profile.FirstName.Should().Be("Ana");
        profile.CvUrl.Should().Be("/uploads/cvs/own.pdf");
        profile.PictureUrl.Should().Be("/uploads/pictures/own.png");
    }
}
