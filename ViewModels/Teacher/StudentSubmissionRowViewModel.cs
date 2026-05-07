namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class StudentSubmissionRowViewModel
{
    public string StudentFullName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    public int? SubmissionId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public string? OriginalFileName { get; set; }

    public decimal? Grade { get; set; }

    public string? TeacherFeedback { get; set; }
}
