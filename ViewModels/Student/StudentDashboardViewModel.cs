namespace SchoolHomeworkTracking.ViewModels.Student;

public class StudentDashboardViewModel
{
    public string StudentFullName { get; set; } = string.Empty;

    public string? ClassName { get; set; }

    public List<StudentAnnouncementViewModel> Announcements { get; set; } = new List<StudentAnnouncementViewModel>();

    public List<StudentAssignmentListItemViewModel> Assignments { get; set; } = new List<StudentAssignmentListItemViewModel>();
}
