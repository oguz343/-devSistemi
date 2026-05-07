namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class TeacherAssignmentDetailsViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string SubjectName { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public string? AssignmentFilePath { get; set; }

    public string? AssignmentOriginalFileName { get; set; }

    public List<StudentSubmissionRowViewModel> Rows { get; set; } = new List<StudentSubmissionRowViewModel>();
}
