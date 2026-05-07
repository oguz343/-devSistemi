namespace SchoolHomeworkTracking.ViewModels.Parent;

public class ParentDashboardViewModel
{
    public string ParentFullName { get; set; } = string.Empty;

    public List<ParentChildHomeworkViewModel> Children { get; set; } = new List<ParentChildHomeworkViewModel>();
}
