namespace SchoolHomeworkTracking.ViewModels.Student;

public class StudentAssignmentDetailsViewModel
{
    public int AssignmentId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string SubjectName { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public bool IsExpired { get; set; }

    public string? AssignmentOriginalFileName { get; set; }

    public int? SubmissionId { get; set; }

    public string? SubmissionOriginalFileName { get; set; }

    public string? SubmissionDescription { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public decimal? Grade { get; set; }

    public string? TeacherFeedback { get; set; }

    public SubmitHomeworkViewModel SubmitHomework { get; set; } = new SubmitHomeworkViewModel();
}
