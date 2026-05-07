namespace SchoolHomeworkTracking.Models;

public class Submission
{
    public int Id { get; set; }

    public int AssignmentId { get; set; }

    public Assignment Assignment { get; set; } = default!;

    public string StudentId { get; set; } = string.Empty;

    public ApplicationUser Student { get; set; } = default!;

    public string FilePath { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.Now;

    public decimal? Grade { get; set; }

    public string? TeacherFeedback { get; set; }
}
