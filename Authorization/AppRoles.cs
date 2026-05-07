namespace SchoolHomeworkTracking.Authorization;

public static class AppRoles
{
    public const string Teacher = "Teacher";
    public const string Student = "Student";
    public const string Parent = "Parent";

    public static readonly string[] All = { Teacher, Student, Parent };
}
