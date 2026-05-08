using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace SchoolHomeworkTracking.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(80)]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(80)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30)]
    public string? StudentNumber { get; set; }

    [StringLength(30)]
    public string? ClassName { get; set; }

    public int? BranchSubjectId { get; set; }

    public Subject? BranchSubject { get; set; }

    public string? ParentId { get; set; }

    public ApplicationUser? Parent { get; set; }

    public ICollection<ApplicationUser> Children { get; set; } = new List<ApplicationUser>();

    public ICollection<Assignment> AssignmentsCreated { get; set; } = new List<Assignment>();

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public bool MustChangePassword { get; set; }

    public DateTime? TemporaryPasswordIssuedAt { get; set; }

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
