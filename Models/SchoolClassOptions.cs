namespace SchoolHomeworkTracking.Models;

public static class SchoolClassOptions
{
    public static readonly string[] Grades = { "9", "10", "11", "12" };

    public static readonly string[] Branches = { "A", "B", "C", "D", "E", "F" };

    public static bool IsValidGrade(string? grade)
    {
        return !string.IsNullOrWhiteSpace(grade) && Grades.Contains(grade.Trim());
    }

    public static bool IsValidBranch(string? branch)
    {
        return !string.IsNullOrWhiteSpace(branch)
            && Branches.Contains(branch.Trim().ToUpperInvariant());
    }

    public static string BuildClassName(string grade, string branch)
    {
        return $"{grade.Trim()}-{branch.Trim().ToUpperInvariant()}";
    }

    public static (string Grade, string Branch) SplitClassName(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            return (string.Empty, string.Empty);
        }

        var parts = className.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return (string.Empty, string.Empty);
        }

        return (parts[0], parts[1].ToUpperInvariant());
    }
}
