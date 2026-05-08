using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SchoolHomeworkTracking.ViewModels.Shared;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class AnnouncementFormViewModel : IClassSelectionViewModel
{
    [Required(ErrorMessage = "Sınıf seviyesi seçilmelidir.")]
    [Display(Name = "Sınıf")]
    public string Grade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şube seçilmelidir.")]
    [Display(Name = "Şube")]
    public string Branch { get; set; } = string.Empty;

    [Required(ErrorMessage = "Duyuru metni zorunludur.")]
    [StringLength(1000, ErrorMessage = "Duyuru metni en fazla 1000 karakter olabilir.")]
    [Display(Name = "Duyuru Metni")]
    public string Message { get; set; } = string.Empty;

    public IEnumerable<SelectListItem> GradeOptions { get; set; } = new List<SelectListItem>();

    public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();
}
