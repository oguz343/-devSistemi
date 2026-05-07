namespace SchoolHomeworkTracking.Services;

public class LocalFileStorageService : IFileStorageService
{
    private const long MaxFileSize = 20 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".doc",
        ".docx",
        ".xls",
        ".xlsx",
        ".ppt",
        ".pptx",
        ".txt",
        ".zip",
        ".rar",
        ".png",
        ".jpg",
        ".jpeg"
    };

    private readonly IWebHostEnvironment _environment;

    public LocalFileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public Task<StoredFile> SaveAssignmentFileAsync(IFormFile file)
    {
        return SaveAsync(file, "assignments");
    }

    public Task<StoredFile> SaveSubmissionFileAsync(IFormFile file)
    {
        return SaveAsync(file, "submissions");
    }

    public void DeleteIfExists(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var fullPath = GetFullPath(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private async Task<StoredFile> SaveAsync(IFormFile file, string folderName)
    {
        if (file.Length == 0)
        {
            throw new InvalidOperationException("Boş dosya yüklenemez.");
        }

        if (file.Length > MaxFileSize)
        {
            throw new InvalidOperationException("Dosya boyutu en fazla 20 MB olabilir.");
        }

        var originalFileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(originalFileName);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Bu dosya türü desteklenmiyor.");
        }

        var webRootPath = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var uploadFolder = Path.Combine(webRootPath, "uploads", folderName);
        Directory.CreateDirectory(uploadFolder);

        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadFolder, storedFileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream);

        return new StoredFile($"/uploads/{folderName}/{storedFileName}", originalFileName);
    }

    private string GetFullPath(string relativePath)
    {
        var webRootPath = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        var safeRelativePath = relativePath
            .TrimStart('/', '\\')
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        return Path.Combine(webRootPath, safeRelativePath);
    }
}
