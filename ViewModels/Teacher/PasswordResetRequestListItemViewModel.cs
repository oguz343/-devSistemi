namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class PasswordResetRequestListItemViewModel
{
    public int Id { get; set; }

    public string StudentFullName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public string ParentFullName { get; set; } = string.Empty;

    public DateTime RequestedAt { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }
}
