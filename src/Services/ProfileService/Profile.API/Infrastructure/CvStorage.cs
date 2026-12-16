namespace Profile.API.Infrastructure;

/// <summary>
/// CVs are stored outside wwwroot so they are never served as static files.
/// They can only be downloaded through the authorized CV endpoint.
/// </summary>
public static class CvStorage
{
    // Prefix of the value stored in CandidateProfile.CvUrl.
    public const string CvUrlPrefix = "/uploads/cvs/";

    public static string GetDirectory(IWebHostEnvironment environment)
    {
        var rootPath = environment.ContentRootPath;
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException("ContentRootPath is not configured.");
        }

        return Path.Combine(rootPath, "storage", "cvs");
    }

    public static string? GetFileName(string? cvUrl)
    {
        if (string.IsNullOrWhiteSpace(cvUrl) || !cvUrl.StartsWith(CvUrlPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var fileName = cvUrl[CvUrlPrefix.Length..];
        if (fileName.Length == 0 || fileName is "." or ".." || fileName != Path.GetFileName(fileName))
        {
            return null;
        }

        return fileName;
    }

    public static void DeleteFile(IWebHostEnvironment environment, string? cvUrl)
    {
        var fileName = GetFileName(cvUrl);
        if (fileName == null)
        {
            return;
        }

        var filePath = Path.Combine(GetDirectory(environment), fileName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }
}
