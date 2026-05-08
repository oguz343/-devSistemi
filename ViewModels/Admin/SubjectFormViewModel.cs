using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Admin;

public class SubjectFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ders adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ders adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Ders Adı")]
    public string Name { get; set; } = string.Empty;
}
