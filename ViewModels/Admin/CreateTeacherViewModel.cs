using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SchoolHomeworkTracking.ViewModels.Admin;

public class CreateTeacherViewModel
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [StringLength(256, ErrorMessage = "Kullanıcı adı en fazla 256 karakter olabilir.")]
    [Display(Name = "Kullanıcı Adı")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Branş dersi seçilmelidir.")]
    [Display(Name = "Branş Dersi")]
    public int? BranchSubjectId { get; set; }

    [Required(ErrorMessage = "Geçici şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Geçici şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Geçici Şifre")]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<SelectListItem> Subjects { get; set; } = new List<SelectListItem>();
}
