namespace SchoolHomeworkTracking.ViewModels.Parent;

public class ParentHomeworkItemViewModel
{
    public int AssignmentId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string SubjectName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public bool IsExpired { get; set; }

    public int? SubmissionId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public decimal? Grade { get; set; }
}
