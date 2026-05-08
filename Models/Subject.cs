namespace SchoolHomeworkTracking.Models;

public class Subject
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    public ICollection<ApplicationUser> Teachers { get; set; } = new List<ApplicationUser>();
}
