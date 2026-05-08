namespace SchoolHomeworkTracking.Models;

public class Announcement
{
    public int Id { get; set; }

    public string TeacherId { get; set; } = string.Empty;

    public ApplicationUser Teacher { get; set; } = default!;

    public string ClassName { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;
}
