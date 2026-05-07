using System.ComponentModel.DataAnnotations;

namespace SchoolHomeworkTracking.ViewModels.Student;

public class SubmitHomeworkViewModel
{
    public int AssignmentId { get; set; }

    [Required(ErrorMessage = "Teslim dosyası seçilmelidir.")]
    [Display(Name = "Teslim Dosyası")]
    public IFormFile? SubmissionFile { get; set; }

    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
}
