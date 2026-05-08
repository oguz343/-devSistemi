using Microsoft.AspNetCore.Mvc.Rendering;

namespace SchoolHomeworkTracking.ViewModels.Shared;

public interface IClassSelectionViewModel
{
    string Grade { get; set; }

    string Branch { get; set; }

    IEnumerable<SelectListItem> GradeOptions { get; set; }

    IEnumerable<SelectListItem> BranchOptions { get; set; }
}
