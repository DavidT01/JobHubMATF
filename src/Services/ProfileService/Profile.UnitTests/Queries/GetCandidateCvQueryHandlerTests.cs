using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Profile.API.Data;
using Profile.API.Entities;
using Profile.API.Features.CandidateProfiles.Queries.GetCandidateCv;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Queries
{
    public class GetCandidateCvQueryHandlerTests
    {
        [Fact]
        public async Task Handle_ExistingCv_ReturnsStoredFile()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var cvsFolder = Path.Combine(root.Path, "storage", "cvs");
            Directory.CreateDirectory(cvsFolder);
            await File.WriteAllTextAsync(Path.Combine(cvsFolder, "stored.pdf"), "cv-content");
            var profile = new CandidateProfile { UserId = "candidate-1", CvUrl = "/uploads/cvs/stored.pdf" };
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();

            var result = await CreateHandler(context, root.Path).Handle(new GetCandidateCvQuery(profile.Id), CancellationToken.None);

            result.Should().NotBeNull();
            result!.FilePath.Should().Be(Path.Combine(cvsFolder, "stored.pdf"));
            result.DownloadFileName.Should().Be("cv.pdf");
        }

        [Fact]
        public async Task Handle_MissingProfile_ReturnsNull()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();

            var result = await CreateHandler(context, root.Path).Handle(new GetCandidateCvQuery(Guid.NewGuid()), CancellationToken.None);

            result.Should().BeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("/uploads/cvs/missing.pdf")]
        public async Task Handle_NoCvOrMissingFile_ReturnsNull(string cvUrl)
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var profile = new CandidateProfile { UserId = "candidate-1", CvUrl = cvUrl };
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();

            var result = await CreateHandler(context, root.Path).Handle(new GetCandidateCvQuery(profile.Id), CancellationToken.None);

            result.Should().BeNull();
        }

        private static GetCandidateCvQueryHandler CreateHandler(ProfileContext context, string rootPath)
        {
            return new GetCandidateCvQueryHandler(
                context,
                TestHelpers.CreateEnvironment(rootPath),
                NullLogger<GetCandidateCvQueryHandler>.Instance);
        }
    }
}
