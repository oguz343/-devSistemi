using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SchoolHomeworkTracking.ViewModels.Shared;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class ImportStudentsViewModel : IClassSelectionViewModel
{
    [Required(ErrorMessage = "Sınıf seviyesi seçilmelidir.")]
    [Display(Name = "Sınıf")]
    public string Grade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şube seçilmelidir.")]
    [Display(Name = "Şube")]
    public string Branch { get; set; } = string.Empty;

    [Required(ErrorMessage = "Excel dosyası seçilmelidir.")]
    [Display(Name = "Excel Dosyası")]
    public IFormFile? ExcelFile { get; set; }

    public IEnumerable<SelectListItem> GradeOptions { get; set; } = new List<SelectListItem>();

    public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();

    public List<ImportedStudentResultViewModel> Results { get; set; } = new List<ImportedStudentResultViewModel>();
}
