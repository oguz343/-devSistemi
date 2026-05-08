using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SchoolHomeworkTracking.ViewModels.Shared;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class EditAssignmentViewModel : IClassSelectionViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Başlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Açıklama en fazla 4000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Ders seçimi zorunludur.")]
    [Display(Name = "Ders")]
    public int? SubjectId { get; set; }

    [Required(ErrorMessage = "Sınıf seviyesi seçilmelidir.")]
    [Display(Name = "Sınıf")]
    public string Grade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şube seçilmelidir.")]
    [Display(Name = "Şube")]
    public string Branch { get; set; } = string.Empty;

    [Required(ErrorMessage = "Son teslim tarihi zorunludur.")]
    [Display(Name = "Son Teslim Tarihi")]
    public DateTime DueDate { get; set; }

    [Display(Name = "Yeni Ödev Dosyası")]
    public IFormFile? AssignmentFile { get; set; }

    public string? CurrentFilePath { get; set; }

    public string? CurrentOriginalFileName { get; set; }

    public IEnumerable<SelectListItem> Subjects { get; set; } = new List<SelectListItem>();

    public IEnumerable<SelectListItem> GradeOptions { get; set; } = new List<SelectListItem>();

    public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();
}
