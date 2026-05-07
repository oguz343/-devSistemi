using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Teacher;

public class CreateStudentViewModel
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
    [StringLength(30, ErrorMessage = "Öğrenci numarası en fazla 30 karakter olabilir.")]
    [Display(Name = "Öğrenci Numarası")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sınıf alanı zorunludur.")]
    [StringLength(30, ErrorMessage = "Sınıf en fazla 30 karakter olabilir.")]
    [Display(Name = "Sınıf")]
    public string ClassName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veli adı soyadı zorunludur.")]
    [StringLength(160, ErrorMessage = "Veli adı soyadı en fazla 160 karakter olabilir.")]
    [Display(Name = "Veli Adı Soyadı")]
    public string ParentName { get; set; } = string.Empty;
}
