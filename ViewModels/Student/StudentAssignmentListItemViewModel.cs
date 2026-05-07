namespace SchoolHomeworkTracking.ViewModels.Student;

public class StudentAssignmentListItemViewModel
{
    public int AssignmentId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string SubjectName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public bool IsExpired { get; set; }

    public bool HasSubmission { get; set; }

    public decimal? Grade { get; set; }

    public string? AssignmentOriginalFileName { get; set; }
}
