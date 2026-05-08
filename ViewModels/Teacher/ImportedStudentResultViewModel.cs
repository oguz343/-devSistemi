namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class ImportedStudentResultViewModel
{
    public int RowNumber { get; set; }

    public string StudentNumber { get; set; } = string.Empty;

    public string StudentFullName { get; set; } = string.Empty;

    public string? ParentUserName { get; set; }

    public string? TemporaryStudentPassword { get; set; }

    public string? TemporaryParentPassword { get; set; }

    public bool IsSuccess { get; set; }

    public string Message { get; set; } = string.Empty;
}
