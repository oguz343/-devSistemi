using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[ApiAuthorize(Roles = AppRoles.Student)]
[Route("api/student")]
public class ApiStudentController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiStudentController(
        ApplicationDbContext context,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments()
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null)
        {
            return Unauthorized();
        }

        return Ok(await BuildStudentAssignmentsAsync(student));
    }

    [HttpGet("assignments/{id:int}")]
    public async Task<IActionResult> AssignmentDetails(int id)
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null || string.IsNullOrWhiteSpace(student.ClassName))
        {
            return Unauthorized();
        }

        var assignment = await _context.Assignments
            .Include(item => item.Subject)
            .FirstOrDefaultAsync(item => item.Id == id && item.ClassName == student.ClassName);

        if (assignment is null)
        {
            return NotFound(new { message = "Odev bulunamadi." });
        }

        var submission = await _context.Submissions.FirstOrDefaultAsync(item =>
            item.AssignmentId == id && item.StudentId == student.Id);

        return Ok(new
        {
            id = assignment.Id,
            title = assignment.Title,
            description = assignment.Description,
            subjectName = assignment.Subject.Name,
            className = assignment.ClassName,
            dueDate = assignment.DueDate,
            isExpired = DateTime.Now > assignment.DueDate,
            assignmentOriginalFileName = assignment.AssignmentOriginalFileName,
            hasAssignmentFile = assignment.AssignmentFilePath != null,
            submissionId = submission?.Id,
            submissionOriginalFileName = submission?.OriginalFileName,
            submissionDescription = submission?.Description,
            submittedAt = submission?.SubmittedAt,
            grade = submission?.Grade,
            teacherFeedback = submission?.TeacherFeedback
        });
    }

    [HttpPost("assignments/{id:int}/submit")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> Submit(int id, [FromForm] ApiSubmitHomeworkRequest request)
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null || string.IsNullOrWhiteSpace(student.ClassName))
        {
            return Unauthorized();
        }

        var assignment = await _context.Assignments
            .FirstOrDefaultAsync(item => item.Id == id && item.ClassName == student.ClassName);
        if (assignment is null)
        {
            return NotFound(new { message = "Odev bulunamadi." });
        }

        if (DateTime.Now > assignment.DueDate)
        {
            return BadRequest(new { message = "Son teslim tarihi gectigi icin dosya yuklenemez." });
        }

        if (request.SubmissionFile is null)
        {
            return BadRequest(new { message = "Teslim dosyasi zorunludur." });
        }

        StoredFile storedFile;
        try
        {
            storedFile = await _fileStorageService.SaveSubmissionFileAsync(request.SubmissionFile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }

        var submission = await _context.Submissions.FirstOrDefaultAsync(item =>
            item.AssignmentId == id && item.StudentId == student.Id);

        if (submission is null)
        {
            submission = new Submission
            {
                AssignmentId = id,
                StudentId = student.Id,
                FilePath = storedFile.RelativePath,
                OriginalFileName = storedFile.OriginalFileName,
                Description = request.Description?.Trim(),
                SubmittedAt = DateTime.Now
            };
            _context.Submissions.Add(submission);
        }
        else
        {
            _fileStorageService.DeleteIfExists(submission.FilePath);
            submission.FilePath = storedFile.RelativePath;
            submission.OriginalFileName = storedFile.OriginalFileName;
            submission.Description = request.Description?.Trim();
            submission.SubmittedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = "Odev tesliminiz kaydedildi.", submissionId = submission.Id });
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> Announcements()
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null || string.IsNullOrWhiteSpace(student.ClassName))
        {
            return Ok(Array.Empty<object>());
        }

        return Ok(await _context.Announcements
            .Include(announcement => announcement.Teacher)
            .Where(announcement => announcement.IsActive && announcement.ClassName == student.ClassName)
            .OrderByDescending(announcement => announcement.CreatedAt)
            .Select(announcement => new
            {
                id = announcement.Id,
                message = announcement.Message,
                teacherFullName = announcement.Teacher.FullName,
                createdAt = announcement.CreatedAt
            })
            .ToListAsync());
    }

    private async Task<List<object>> BuildStudentAssignmentsAsync(ApplicationUser student)
    {
        if (string.IsNullOrWhiteSpace(student.ClassName))
        {
            return new List<object>();
        }

        var assignments = await _context.Assignments
            .Include(assignment => assignment.Subject)
            .Where(assignment => assignment.ClassName == student.ClassName)
            .OrderBy(assignment => assignment.DueDate)
            .ToListAsync();

        var assignmentIds = assignments.Select(assignment => assignment.Id).ToList();
        var submissions = await _context.Submissions
            .Where(submission => submission.StudentId == student.Id && assignmentIds.Contains(submission.AssignmentId))
            .ToDictionaryAsync(submission => submission.AssignmentId);

        return assignments.Select(assignment =>
        {
            submissions.TryGetValue(assignment.Id, out var submission);
            return (object)new
            {
                id = assignment.Id,
                title = assignment.Title,
                description = assignment.Description,
                subjectName = assignment.Subject.Name,
                className = assignment.ClassName,
                dueDate = assignment.DueDate,
                isExpired = DateTime.Now > assignment.DueDate,
                hasSubmission = submission is not null,
                submittedAt = submission?.SubmittedAt,
                grade = submission?.Grade,
                teacherFeedback = submission?.TeacherFeedback,
                assignmentOriginalFileName = assignment.AssignmentOriginalFileName,
                hasAssignmentFile = assignment.AssignmentFilePath != null,
                submissionId = submission?.Id,
                submissionOriginalFileName = submission?.OriginalFileName
            };
        }).ToList();
    }
}

public sealed class ApiSubmitHomeworkRequest
{
    public string? Description { get; set; }

    public IFormFile? SubmissionFile { get; set; }
}
