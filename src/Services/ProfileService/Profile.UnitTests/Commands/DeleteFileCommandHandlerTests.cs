using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Profile.API.Entities;
using Profile.API.Features.CandidateProfiles.Commands.DeleteCv;
using Profile.API.Features.CandidateProfiles.Commands.DeletePicture;
using Profile.API.Features.CompanyProfiles.Commands.DeleteLogo;
using Profile.API.Features.Events;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Commands
{
    public class DeleteFileHandlerTests
    {
        [Fact]
        public async Task DeleteCandidatePicture_ExistingPicture_ClearsUrlAndDeletesFile()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var filePath = CreateStoredFile(root.Path, "uploads", "pictures", "picture.png");
            var profile = new CandidateProfile { UserId = "candidate-1", PictureUrl = "/uploads/pictures/picture.png" };
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();
            var handler = new DeleteCandidatePictureCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCandidatePictureCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCandidatePictureCommand(profile.Id), CancellationToken.None);

            result.Should().BeTrue();
            profile.PictureUrl.Should().BeNull();
            profile.ModifiedAt.Should().NotBeNull();
            File.Exists(filePath).Should().BeFalse();
        }

        [Fact]
        public async Task DeleteCandidatePicture_MissingProfile_ReturnsFalse()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var handler = new DeleteCandidatePictureCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCandidatePictureCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCandidatePictureCommand(Guid.NewGuid()), CancellationToken.None);

            result.Should().BeFalse();
        }

        [Fact]
        public async Task DeleteCandidateCv_ExistingCv_ClearsUrlDeletesFileAndPublishesUpdate()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var filePath = CreateStoredFile(root.Path, "storage", "cvs", "resume.pdf");
            var profile = new CandidateProfile { UserId = "candidate-1", CvUrl = "/uploads/cvs/resume.pdf" };
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();
            var handler = new DeleteCandidateCvCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCandidateCvCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCandidateCvCommand(profile.Id), CancellationToken.None);

            result.Should().BeTrue();
            profile.CvUrl.Should().BeEmpty();
            profile.ModifiedAt.Should().NotBeNull();
            File.Exists(filePath).Should().BeFalse();
            context.OutboxMessages.Should().ContainSingle(message =>
                message.AggregateId == profile.Id && message.EventType == CandidateProfileLifecycleEvent.UpdatedType);
        }

        [Fact]
        public async Task DeleteCandidateCv_MissingProfile_ReturnsFalse()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var handler = new DeleteCandidateCvCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCandidateCvCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCandidateCvCommand(Guid.NewGuid()), CancellationToken.None);

            result.Should().BeFalse();
            context.OutboxMessages.Should().BeEmpty();
        }

        [Fact]
        public async Task DeleteCompanyLogo_ExistingLogo_ClearsUrlAndDeletesFile()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var filePath = CreateStoredFile(root.Path, "uploads", "logos", "logo.jpg");
            var profile = new CompanyProfile { UserId = "company-1", LogoUrl = "/uploads/logos/logo.jpg" };
            context.CompanyProfiles.Add(profile);
            await context.SaveChangesAsync();
            var handler = new DeleteCompanyLogoCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCompanyLogoCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCompanyLogoCommand(profile.Id), CancellationToken.None);

            result.Should().BeTrue();
            profile.LogoUrl.Should().BeNull();
            profile.ModifiedAt.Should().NotBeNull();
            File.Exists(filePath).Should().BeFalse();
        }

        [Fact]
        public async Task DeleteCompanyLogo_MissingProfile_ReturnsFalse()
        {
            using var context = TestHelpers.CreateDbContext();
            using var root = TestHelpers.CreateTemporaryRoot();
            var handler = new DeleteCompanyLogoCommandHandler(
                context,
                TestHelpers.CreateEnvironment(root.Path),
                NullLogger<DeleteCompanyLogoCommandHandler>.Instance);

            var result = await handler.Handle(new DeleteCompanyLogoCommand(Guid.NewGuid()), CancellationToken.None);

            result.Should().BeFalse();
        }

        private static string CreateStoredFile(string rootPath, string storageFolder, string folder, string fileName)
        {
            var directory = Path.Combine(rootPath, storageFolder, folder);
            Directory.CreateDirectory(directory);
            var filePath = Path.Combine(directory, fileName);
            File.WriteAllText(filePath, "content");
            return filePath;
        }
    }
}
