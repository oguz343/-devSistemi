using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Account;

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Giriş bilgisi zorunludur.")]
    [StringLength(256, ErrorMessage = "Giriş bilgisi en fazla 256 karakter olabilir.")]
    [Display(Name = "Öğrenci Numarası / Kullanıcı Adı")]
    public string StudentNumber { get; set; } = string.Empty;
}
