using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[ApiAuthorize]
[Route("api/dashboard")]
public class ApiDashboardController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiDashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        if (user.MustChangePassword)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Devam etmek için yeni şifre oluşturulmalıdır.",
                requiresPasswordChange = true
            });
        }

        if (User.IsInRole(AppRoles.Admin))
        {
            return Ok(await GetAdminDashboardAsync());
        }

        if (User.IsInRole(AppRoles.Teacher))
        {
            return Ok(await GetTeacherDashboardAsync(user.Id));
        }

        if (User.IsInRole(AppRoles.Student))
        {
            return Ok(await GetStudentDashboardAsync(user));
        }

        if (User.IsInRole(AppRoles.Parent))
        {
            return Ok(await GetParentDashboardAsync(user));
        }

        return Forbid();
    }

    private async Task<object> GetAdminDashboardAsync()
    {
        return new
        {
            role = AppRoles.Admin,
            subjectCount = await _context.Subjects.CountAsync(),
            teacherCount = (await _userManager.GetUsersInRoleAsync(AppRoles.Teacher)).Count,
            studentCount = await _context.Users.CountAsync(user => user.StudentNumber != null),
            pendingPasswordRequestCount = await _context.PasswordResetRequests.CountAsync(request => !request.IsCompleted)
        };
    }

    private async Task<object> GetTeacherDashboardAsync(string teacherId)
    {
        var assignments = _context.Assignments.Where(assignment => assignment.TeacherId == teacherId);
        return new
        {
            role = AppRoles.Teacher,
            assignmentCount = await assignments.CountAsync(),
            studentCount = await _context.Users.CountAsync(user => user.StudentNumber != null),
            submissionCount = await _context.Submissions.CountAsync(submission => submission.Assignment.TeacherId == teacherId),
            ungradedSubmissionCount = await _context.Submissions.CountAsync(submission => submission.Assignment.TeacherId == teacherId && submission.Grade == null),
            recentAssignments = await assignments
                .Include(assignment => assignment.Subject)
                .OrderByDescending(assignment => assignment.CreatedAt)
                .Take(10)
                .Select(assignment => new
                {
                    id = assignment.Id,
                    title = assignment.Title,
                    subjectName = assignment.Subject.Name,
                    className = assignment.ClassName,
                    dueDate = assignment.DueDate
                })
                .ToListAsync()
        };
    }

    private async Task<object> GetStudentDashboardAsync(ApplicationUser student)
    {
        var assignments = string.IsNullOrWhiteSpace(student.ClassName)
            ? new List<object>()
            : await BuildStudentAssignmentsAsync(student);

        var announcements = string.IsNullOrWhiteSpace(student.ClassName)
            ? new List<object>()
            : await _context.Announcements
                .Include(announcement => announcement.Teacher)
                .Where(announcement => announcement.IsActive && announcement.ClassName == student.ClassName)
                .OrderByDescending(announcement => announcement.CreatedAt)
                .Take(10)
                .Select(announcement => new
                {
                    message = announcement.Message,
                    teacherFullName = announcement.Teacher.FullName,
                    createdAt = announcement.CreatedAt
                })
                .Cast<object>()
                .ToListAsync();

        return new
        {
            role = AppRoles.Student,
            fullName = student.FullName,
            className = student.ClassName,
            announcements,
            assignments
        };
    }

    private async Task<object> GetParentDashboardAsync(ApplicationUser parent)
    {
        var children = await _context.Users
            .Where(user => user.ParentId == parent.Id)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ToListAsync();

        var childResults = new List<object>();
        foreach (var child in children)
        {
            childResults.Add(new
            {
                fullName = child.FullName,
                studentNumber = child.StudentNumber,
                className = child.ClassName,
                assignments = string.IsNullOrWhiteSpace(child.ClassName)
                    ? new List<object>()
                    : await BuildStudentAssignmentsAsync(child)
            });
        }

        return new
        {
            role = AppRoles.Parent,
            fullName = parent.FullName,
            children = childResults
        };
    }

    private async Task<List<object>> BuildStudentAssignmentsAsync(ApplicationUser student)
    {
        var assignments = await _context.Assignments
            .Include(assignment => assignment.Subject)
            .Where(assignment => assignment.ClassName == student.ClassName)
            .OrderBy(assignment => assignment.DueDate)
            .ToListAsync();

        var assignmentIds = assignments.Select(assignment => assignment.Id).ToList();
        var submissions = await _context.Submissions
            .Where(submission => submission.StudentId == student.Id && assignmentIds.Contains(submission.AssignmentId))
            .ToDictionaryAsync(submission => submission.AssignmentId);

        return assignments
            .Select(assignment =>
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
                    teacherFeedback = submission?.TeacherFeedback
                };
            })
            .ToList();
    }
}
