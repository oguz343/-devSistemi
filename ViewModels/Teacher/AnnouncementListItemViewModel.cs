namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class AnnouncementListItemViewModel
{
    public int Id { get; set; }

    public string ClassName { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }
}
