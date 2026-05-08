namespace SchoolHomeworkTracking.Models;

public class PasswordResetRequest
{
    public int Id { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public ApplicationUser Student { get; set; } = default!;

    public DateTime RequestedAt { get; set; } = DateTime.Now;

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? CompletedByTeacherId { get; set; }

    public ApplicationUser? CompletedByTeacher { get; set; }

    public string? CompletedByAdminId { get; set; }

    public ApplicationUser? CompletedByAdmin { get; set; }
}
