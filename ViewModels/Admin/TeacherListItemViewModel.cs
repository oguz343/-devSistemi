namespace SchoolHomeworkTracking.ViewModels.Admin;

public class TeacherListItemViewModel
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string BranchSubjectName { get; set; } = string.Empty;

    public int AssignmentCount { get; set; }
}
