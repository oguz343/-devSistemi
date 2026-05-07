namespace SchoolHomeworkTracking.ViewModels.Parent;

public class ParentChildHomeworkViewModel
{
    public string StudentFullName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    public string? ClassName { get; set; }

    public List<ParentHomeworkItemViewModel> Homeworks { get; set; } = new List<ParentHomeworkItemViewModel>();
}
