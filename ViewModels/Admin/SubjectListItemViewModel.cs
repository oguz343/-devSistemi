namespace SchoolHomeworkTracking.ViewModels.Admin;

public class SubjectListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int AssignmentCount { get; set; }

    public int TeacherCount { get; set; }
}
