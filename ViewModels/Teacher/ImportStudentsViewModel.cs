using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class ImportStudentsViewModel
{
    [Required(ErrorMessage = "Sınıf alanı zorunludur.")]
    [StringLength(30, ErrorMessage = "Sınıf en fazla 30 karakter olabilir.")]
    [Display(Name = "Sınıf")]
    public string ClassName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Excel dosyası seçilmelidir.")]
    [Display(Name = "Excel Dosyası")]
    public IFormFile? ExcelFile { get; set; }

    public List<ImportedStudentResultViewModel> Results { get; set; } = new List<ImportedStudentResultViewModel>();
}
