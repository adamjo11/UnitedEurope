namespace SkillPledge.Services;

// Stores one optional picture per project as a file: wwwroot/uploads/projects/{projectId}.{ext}
// (no database column needed). Projects without a picture keep their category cover.
public class ProjectImageStore(IWebHostEnvironment environment)
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    // Formats every modern browser can show (.jfif is how Windows often saves downloaded JPGs)
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".jfif", ".png", ".webp", ".gif", ".avif"];

    private string Folder => Path.Combine(environment.WebRootPath, "uploads", "projects");

    // Returns an error text when the file is not a valid picture, otherwise null
    public static string? Validate(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (extension is ".heic" or ".heif")
        {
            return "iPhone HEIC photos cannot be shown in a browser. Save the photo as JPG first (e.g. take a screenshot of it).";
        }

        if (!AllowedExtensions.Contains(extension))
        {
            return "Upload a JPG, PNG, WebP, GIF or AVIF picture.";
        }

        if (file.Length == 0 || file.Length > MaxBytes)
        {
            return "The picture must be smaller than 2 MB.";
        }

        // Some browsers send an empty or generic content type, so only reject clear non-images
        if (!string.IsNullOrEmpty(file.ContentType)
            && file.ContentType != "application/octet-stream"
            && !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return "This file is not a picture.";
        }

        return null;
    }

    // URL of the project's picture (with a version so a new upload is shown at once), or null
    public string? GetUrl(int projectId)
    {
        var path = FindFile(projectId);
        if (path is null)
        {
            return null;
        }

        var version = File.GetLastWriteTimeUtc(path).Ticks;
        return $"/uploads/projects/{Path.GetFileName(path)}?v={version}";
    }

    public async Task SaveAsync(int projectId, IFormFile file)
    {
        Directory.CreateDirectory(Folder);
        Delete(projectId);

        // The file name is built from the project id, never from the uploaded name
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var path = Path.Combine(Folder, $"{projectId}{extension}");

        await using var stream = File.Create(path);
        await file.CopyToAsync(stream);
    }

    public void Delete(int projectId)
    {
        foreach (var extension in AllowedExtensions)
        {
            var path = Path.Combine(Folder, $"{projectId}{extension}");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private string? FindFile(int projectId) =>
        AllowedExtensions
            .Select(extension => Path.Combine(Folder, $"{projectId}{extension}"))
            .FirstOrDefault(File.Exists);
}
