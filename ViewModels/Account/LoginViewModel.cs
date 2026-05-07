using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Öğrenci numarası veya kullanıcı adı zorunludur.")]
    [Display(Name = "Öğrenci Numarası veya Kullanıcı Adı")]
    public string UserNameOrStudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
