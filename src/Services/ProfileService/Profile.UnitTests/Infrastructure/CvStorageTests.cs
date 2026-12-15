using FluentAssertions;
using Profile.API.Infrastructure;
using Profile.UnitTests.Common;

namespace Profile.UnitTests.Infrastructure
{
    public class CvStorageTests
    {
        [Theory]
        [InlineData("/uploads/cvs/abc.pdf", "abc.pdf")]
        [InlineData("", null)]
        [InlineData(null, null)]
        [InlineData("/uploads/pictures/abc.png", null)]
        [InlineData("/uploads/cvs/", null)]
        [InlineData("/uploads/cvs/..", null)]
        [InlineData("/uploads/cvs/../abc.pdf", null)]
        public void GetFileName_ReturnsOnlySafeCvFileNames(string? cvUrl, string? expected)
        {
            CvStorage.GetFileName(cvUrl).Should().Be(expected);
        }

        [Fact]
        public void GetDirectory_UsesStorageFolderUnderContentRoot()
        {
            using var root = TestHelpers.CreateTemporaryRoot();

            var directory = CvStorage.GetDirectory(TestHelpers.CreateEnvironment(root.Path));

            directory.Should().Be(Path.Combine(root.Path, "storage", "cvs"));
        }
    }
}
