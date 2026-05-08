namespace SchoolHomeworkTracking.ViewModels.Admin;

public class UserPasswordListItemViewModel
{
    public string Id { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public string? StudentNumber { get; set; }

    public string? ClassName { get; set; }

    public string? ParentUserName { get; set; }

    public bool MustChangePassword { get; set; }

    public bool HasPendingRequest { get; set; }

    public DateTime? TemporaryPasswordIssuedAt { get; set; }
}

