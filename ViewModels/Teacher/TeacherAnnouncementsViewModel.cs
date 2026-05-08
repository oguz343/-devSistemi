namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class TeacherAnnouncementsViewModel
{
    public AnnouncementFormViewModel Form { get; set; } = new AnnouncementFormViewModel();

    public List<AnnouncementListItemViewModel> Announcements { get; set; } = new List<AnnouncementListItemViewModel>();
}
