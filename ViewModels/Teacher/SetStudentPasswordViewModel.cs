using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class SetStudentPasswordViewModel
{
    public int RequestId { get; set; }

    public string StudentFullName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    public string ClassName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Geçici şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Geçici şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Geçici Şifre")]
    public string NewPassword { get; set; } = string.Empty;
}
