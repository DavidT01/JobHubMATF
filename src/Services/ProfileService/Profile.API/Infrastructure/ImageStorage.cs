namespace Profile.API.Infrastructure;

/// <summary>
/// Profile pictures and company logos are public files stored under wwwroot/uploads.
/// </summary>
public static class ImageStorage
{
    public const string PicturesFolder = "pictures";
    public const string LogosFolder = "logos";

    public static string GetDirectory(IWebHostEnvironment environment, string folder)
    {
        var rootPath = environment.WebRootPath ?? throw new InvalidOperationException("WebRootPath is not configured.");
        return Path.Combine(rootPath, "uploads", folder);
    }

    public static string GetUrl(string folder, string fileName) => $"/uploads/{folder}/{fileName}";

    public static void DeleteFile(IWebHostEnvironment environment, string folder, string? fileUrl)
    {
        if (string.IsNullOrEmpty(fileUrl))
        {
            return;
        }

        var filePath = Path.Combine(GetDirectory(environment, folder), Path.GetFileName(fileUrl));
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }
}
