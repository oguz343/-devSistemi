namespace SchoolHomeworkTracking.Models;

public class Assignment
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SubjectId { get; set; }

    public Subject Subject { get; set; } = default!;

    public string ClassName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public string? AssignmentFilePath { get; set; }

    public string? AssignmentOriginalFileName { get; set; }

    public string TeacherId { get; set; } = string.Empty;

    public ApplicationUser Teacher { get; set; } = default!;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
