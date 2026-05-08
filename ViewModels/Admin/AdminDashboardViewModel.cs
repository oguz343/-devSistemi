namespace SchoolHomeworkTracking.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int SubjectCount { get; set; }

    public int TeacherCount { get; set; }

    public int StudentCount { get; set; }

    public int PendingPasswordRequestCount { get; set; }

    public List<TeacherListItemViewModel> RecentTeachers { get; set; } = new List<TeacherListItemViewModel>();
}
