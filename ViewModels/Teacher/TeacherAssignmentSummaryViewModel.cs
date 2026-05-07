namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class TeacherAssignmentSummaryViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string SubjectName { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public int SubmissionCount { get; set; }
}
