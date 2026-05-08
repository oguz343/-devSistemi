using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[Route("api/files")]
public class ApiFilesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IMemoryCache _memoryCache;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiFilesController(
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        IMemoryCache memoryCache,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _environment = environment;
        _memoryCache = memoryCache;
        _userManager = userManager;
    }

    [HttpPost("assignment/{id:int}/link")]
    [ApiAuthorize]
    public async Task<IActionResult> AssignmentLink(int id)
    {
        var assignment = await _context.Assignments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (assignment is null || string.IsNullOrWhiteSpace(assignment.AssignmentFilePath))
        {
            return NotFound(new { message = "Dosya bulunamadi." });
        }

        if (!await CanAccessAssignmentAsync(assignment))
        {
            return Forbid();
        }

        return Ok(CreateDownloadLink(assignment.AssignmentFilePath, assignment.AssignmentOriginalFileName));
    }

    [HttpPost("submission/{id:int}/link")]
    [ApiAuthorize]
    public async Task<IActionResult> SubmissionLink(int id)
    {
        var submission = await _context.Submissions
            .AsNoTracking()
            .Include(item => item.Assignment)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (submission is null)
        {
            return NotFound(new { message = "Dosya bulunamadi." });
        }

        if (!await CanAccessSubmissionAsync(submission))
        {
            return Forbid();
        }

        return Ok(CreateDownloadLink(submission.FilePath, submission.OriginalFileName));
    }

    [HttpGet("download/{token}")]
    [AllowAnonymous]
    public IActionResult Download(string token)
    {
        if (!_memoryCache.TryGetValue<DownloadTicket>(CacheKey(token), out var ticket) || ticket is null)
        {
            return NotFound("Dosya baglantisi suresi doldu.");
        }

        _memoryCache.Remove(CacheKey(token));
        return DownloadFile(ticket.RelativePath, ticket.OriginalFileName);
    }

    private object CreateDownloadLink(string relativePath, string? originalFileName)
    {
        var token = Guid.NewGuid().ToString("N");
        _memoryCache.Set(CacheKey(token), new DownloadTicket(relativePath, originalFileName), TimeSpan.FromMinutes(5));

        var url = Url.ActionLink(nameof(Download), values: new { token })
            ?? $"{Request.Scheme}://{Request.Host}/api/files/download/{token}";

        return new
        {
            url,
            expiresInSeconds = 300,
            fileName = originalFileName
        };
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
            return NotFound("Dosya bulunamadi.");
        }

        return PhysicalFile(fullPath, "application/octet-stream", originalFileName ?? Path.GetFileName(fullPath));
    }

    private static string CacheKey(string token)
    {
        return $"download-ticket:{token}";
    }

    private sealed record DownloadTicket(string RelativePath, string? OriginalFileName);
}
