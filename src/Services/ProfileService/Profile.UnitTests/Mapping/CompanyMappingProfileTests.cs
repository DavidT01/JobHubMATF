using FluentAssertions;
using Profile.API.Entities;
using Profile.API.Features.CompanyProfiles.Commands.UpdateCompany;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Mapping;

public class CompanyMappingProfileTests
{
    [Fact]
    public void MapUpdateCommand_KeepsStoredLogoUrl()
    {
        var profile = new CompanyProfile { LogoUrl = "/uploads/logos/own.png" };

        TestHelpers.CreateMapper().Map(new UpdateCompanyProfileCommand { CompanyName = "JobHub" }, profile);

        profile.CompanyName.Should().Be("JobHub");
        profile.LogoUrl.Should().Be("/uploads/logos/own.png");
    }
}
