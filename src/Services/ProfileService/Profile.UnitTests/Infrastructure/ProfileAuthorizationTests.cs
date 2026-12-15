using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Profile.API.Data;
using Profile.API.Entities;
using Profile.API.Exceptions;
using Profile.API.Infrastructure;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Infrastructure
{
    public class ProfileAuthorizationTests
    {
        [Theory]
        [InlineData("Employer")]
        [InlineData("Admin")]
        public async Task EnsureCanReadCandidateCv_EmployerOrAdmin_IsAllowedForAnyCandidate(string role)
        {
            using var context = TestHelpers.CreateDbContext();
            var profile = await AddCandidateAsync(context, "candidate-1");
            var authorization = CreateAuthorization(context, "user-2", role);

            var action = () => authorization.EnsureCanReadCandidateCvAsync(profile.Id, CancellationToken.None);

            await action.Should().NotThrowAsync();
        }

        [Fact]
        public async Task EnsureCanReadCandidateCv_Owner_IsAllowed()
        {
            using var context = TestHelpers.CreateDbContext();
            var profile = await AddCandidateAsync(context, "candidate-1");
            var authorization = CreateAuthorization(context, "candidate-1", "Candidate");

            var action = () => authorization.EnsureCanReadCandidateCvAsync(profile.Id, CancellationToken.None);

            await action.Should().NotThrowAsync();
        }

        [Fact]
        public async Task EnsureCanReadCandidateCv_OtherCandidate_IsForbidden()
        {
            using var context = TestHelpers.CreateDbContext();
            var profile = await AddCandidateAsync(context, "candidate-1");
            var authorization = CreateAuthorization(context, "candidate-2", "Candidate");

            var action = () => authorization.EnsureCanReadCandidateCvAsync(profile.Id, CancellationToken.None);

            await action.Should().ThrowAsync<ProfileForbiddenException>();
        }

        private static async Task<CandidateProfile> AddCandidateAsync(ProfileContext context, string userId)
        {
            var profile = new CandidateProfile { UserId = userId };
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();
            return profile;
        }

        private static ProfileAuthorization CreateAuthorization(ProfileContext context, string userId, string role)
        {
            var identity = new ClaimsIdentity(
                [new Claim("sub", userId), new Claim(ClaimTypes.Role, role)],
                "Test");
            var accessor = new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };

            return new ProfileAuthorization(accessor, context);
        }
    }
}
