using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;
using SchoolHomeworkTracking.ViewModels.Student;

namespace SchoolHomeworkTracking.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentController(
        ApplicationDbContext context,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null)
        {
            return Challenge();
        }

        var assignments = await GetAssignmentsForStudentAsync(student);
        var announcements = await GetAnnouncementsForStudentAsync(student);
        var model = new StudentDashboardViewModel
        {
            StudentFullName = student.FullName,
            ClassName = student.ClassName,
            Announcements = announcements,
            Assignments = assignments
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> AssignmentDetails(int id)
    {
        var model = await BuildAssignmentDetailsAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([Bind(Prefix = "SubmitHomework")] SubmitHomeworkViewModel model)
    {
        var detailsModel = await BuildAssignmentDetailsAsync(model.AssignmentId);
        if (detailsModel is null)
        {
            return NotFound();
        }

        detailsModel.SubmitHomework.Description = model.Description;

        if (detailsModel.IsExpired)
        {
            TempData["Error"] = "Son teslim tarihi geçtiği için dosya yüklenemez.";
            return RedirectToAction(nameof(AssignmentDetails), new { id = model.AssignmentId });
        }

        if (!ModelState.IsValid)
        {
            return View("AssignmentDetails", detailsModel);
        }

        var student = await _userManager.GetUserAsync(User);
        if (student is null)
        {
            return Challenge();
        }

        StoredFile storedFile;
        try
        {
            storedFile = await _fileStorageService.SaveSubmissionFileAsync(model.SubmissionFile!);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError("SubmitHomework.SubmissionFile", exception.Message);
            return View("AssignmentDetails", detailsModel);
        }

        var submission = await _context.Submissions.FirstOrDefaultAsync(item =>
            item.AssignmentId == model.AssignmentId && item.StudentId == student.Id);

        if (submission is null)
        {
            submission = new Submission
            {
                AssignmentId = model.AssignmentId,
                StudentId = student.Id,
                FilePath = storedFile.RelativePath,
                OriginalFileName = storedFile.OriginalFileName,
                Description = model.Description?.Trim(),
                SubmittedAt = DateTime.Now
            };
            _context.Submissions.Add(submission);
        }
        else
        {
            _fileStorageService.DeleteIfExists(submission.FilePath);
            submission.FilePath = storedFile.RelativePath;
            submission.OriginalFileName = storedFile.OriginalFileName;
            submission.Description = model.Description?.Trim();
            submission.SubmittedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Ödev tesliminiz kaydedildi.";

        return RedirectToAction(nameof(AssignmentDetails), new { id = model.AssignmentId });
    }

    private async Task<List<StudentAnnouncementViewModel>> GetAnnouncementsForStudentAsync(ApplicationUser student)
    {
        if (string.IsNullOrWhiteSpace(student.ClassName))
        {
            return new List<StudentAnnouncementViewModel>();
        }

        return await _context.Announcements
            .Include(announcement => announcement.Teacher)
            .Where(announcement => announcement.IsActive && announcement.ClassName == student.ClassName)
            .OrderByDescending(announcement => announcement.CreatedAt)
            .Take(5)
            .Select(announcement => new StudentAnnouncementViewModel
            {
                Message = announcement.Message,
                TeacherFullName = announcement.Teacher.FullName,
                CreatedAt = announcement.CreatedAt
            })
            .ToListAsync();
    }

    private async Task<List<StudentAssignmentListItemViewModel>> GetAssignmentsForStudentAsync(ApplicationUser student)
    {
        if (string.IsNullOrWhiteSpace(student.ClassName))
        {
            return new List<StudentAssignmentListItemViewModel>();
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
            return new StudentAssignmentListItemViewModel
            {
                AssignmentId = assignment.Id,
                Title = assignment.Title,
                SubjectName = assignment.Subject.Name,
                DueDate = assignment.DueDate,
                IsExpired = DateTime.Now > assignment.DueDate,
                HasSubmission = submission is not null,
                Grade = submission?.Grade,
                AssignmentOriginalFileName = assignment.AssignmentOriginalFileName
            };
        }).ToList();
    }

    private async Task<StudentAssignmentDetailsViewModel?> BuildAssignmentDetailsAsync(int assignmentId)
    {
        var student = await _userManager.GetUserAsync(User);
        if (student is null || string.IsNullOrWhiteSpace(student.ClassName))
        {
            return null;
        }

        var assignment = await _context.Assignments
            .Include(item => item.Subject)
            .FirstOrDefaultAsync(item => item.Id == assignmentId && item.ClassName == student.ClassName);

        if (assignment is null)
        {
            return null;
        }

        var submission = await _context.Submissions.FirstOrDefaultAsync(item =>
            item.AssignmentId == assignmentId && item.StudentId == student.Id);

        return new StudentAssignmentDetailsViewModel
        {
            AssignmentId = assignment.Id,
            Title = assignment.Title,
            Description = assignment.Description,
            SubjectName = assignment.Subject.Name,
            ClassName = assignment.ClassName,
            DueDate = assignment.DueDate,
            IsExpired = DateTime.Now > assignment.DueDate,
            AssignmentOriginalFileName = assignment.AssignmentOriginalFileName,
            SubmissionId = submission?.Id,
            SubmissionOriginalFileName = submission?.OriginalFileName,
            SubmissionDescription = submission?.Description,
            SubmittedAt = submission?.SubmittedAt,
            Grade = submission?.Grade,
            TeacherFeedback = submission?.TeacherFeedback,
            SubmitHomework = new SubmitHomeworkViewModel { AssignmentId = assignment.Id }
        };
    }
}
