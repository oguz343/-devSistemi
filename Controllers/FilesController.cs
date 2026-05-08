using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Controllers;

[Authorize]
public class FilesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly UserManager<ApplicationUser> _userManager;

    public FilesController(
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _environment = environment;
        _userManager = userManager;
    }

    public async Task<IActionResult> Assignment(int id)
    {
        var assignment = await _context.Assignments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (assignment is null || string.IsNullOrWhiteSpace(assignment.AssignmentFilePath))
        {
            return NotFound("Dosya bulunamadı.");
        }

        if (!await CanAccessAssignmentAsync(assignment))
        {
            return Forbid();
        }

        return DownloadFile(assignment.AssignmentFilePath, assignment.AssignmentOriginalFileName);
    }

    public async Task<IActionResult> Submission(int id)
    {
        var submission = await _context.Submissions
            .AsNoTracking()
            .Include(item => item.Assignment)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (submission is null)
        {
            return NotFound("Dosya bulunamadı.");
        }

        if (!await CanAccessSubmissionAsync(submission))
        {
            return Forbid();
        }

        return DownloadFile(submission.FilePath, submission.OriginalFileName);
    }

    private async Task<bool> CanAccessAssignmentAsync(Assignment assignment)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return false;
        }

        if (User.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        if (User.IsInRole(AppRoles.Teacher))
        {
            return assignment.TeacherId == user.Id;
        }

        if (User.IsInRole(AppRoles.Student))
        {
            return user.ClassName == assignment.ClassName;
        }

        if (User.IsInRole(AppRoles.Parent))
        {
            return await _context.Users.AnyAsync(child => child.ParentId == user.Id && child.ClassName == assignment.ClassName);
        }

        return false;
    }

    private async Task<bool> CanAccessSubmissionAsync(Submission submission)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return false;
        }

        if (User.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        if (User.IsInRole(AppRoles.Teacher))
        {
            return submission.Assignment.TeacherId == user.Id;
        }

        if (User.IsInRole(AppRoles.Student))
        {
            return submission.StudentId == user.Id;
        }

        if (User.IsInRole(AppRoles.Parent))
        {
            return await _context.Users.AnyAsync(child => child.ParentId == user.Id && child.Id == submission.StudentId);
        }

        return false;
    }

    private IActionResult DownloadFile(string relativePath, string? originalFileName)
    {
        var webRootPath = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var safeRelativePath = relativePath
            .TrimStart('/', '\\')
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(webRootPath, safeRelativePath);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound("Dosya bulunamadı.");
        }

        return PhysicalFile(fullPath, "application/octet-stream", originalFileName ?? Path.GetFileName(fullPath));
    }
}
