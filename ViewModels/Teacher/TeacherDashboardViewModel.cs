namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class TeacherDashboardViewModel
{
    public int AssignmentCount { get; set; }

    public int StudentCount { get; set; }

    public int SubmissionCount { get; set; }

    public int UngradedSubmissionCount { get; set; }

    public int PendingPasswordRequestCount { get; set; }

    public List<TeacherAssignmentSummaryViewModel> RecentAssignments { get; set; } = new List<TeacherAssignmentSummaryViewModel>();

    public List<PasswordResetRequestListItemViewModel> RecentPasswordRequests { get; set; } = new List<PasswordResetRequestListItemViewModel>();
}
