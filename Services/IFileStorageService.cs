namespace SchoolHomeworkTracking.Services;

public interface IFileStorageService
{
    Task<StoredFile> SaveAssignmentFileAsync(IFormFile file);

    Task<StoredFile> SaveSubmissionFileAsync(IFormFile file);

    void DeleteIfExists(string? relativePath);
}
