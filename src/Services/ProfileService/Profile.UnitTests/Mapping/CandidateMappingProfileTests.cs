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
    public void MapUpdateCommand_WithOtherCvUrl_KeepsUploadedCv()
    {
        var profile = new Profile.API.Entities.CandidateProfile { CvUrl = "/uploads/cvs/own.pdf" };

        TestHelpers.CreateMapper().Map(new UpdateCandidateProfileCommand { CvUrl = "/uploads/cvs/other.pdf" }, profile);

        profile.CvUrl.Should().Be("/uploads/cvs/own.pdf");
    }

    [Fact]
    public void MapUpdateCommand_WithEmptyCvUrl_ClearsCv()
    {
        var profile = new Profile.API.Entities.CandidateProfile { CvUrl = "/uploads/cvs/own.pdf" };

        TestHelpers.CreateMapper().Map(new UpdateCandidateProfileCommand { CvUrl = "" }, profile);

        profile.CvUrl.Should().BeEmpty();
    }
}
