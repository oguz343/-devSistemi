using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.ViewModels.Parent;

namespace SchoolHomeworkTracking.Controllers;

[Authorize(Roles = AppRoles.Parent)]
public class ParentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ParentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var parent = await _userManager.GetUserAsync(User);
        if (parent is null)
        {
            return Challenge();
        }

        var children = await _context.Users
            .Where(user => user.ParentId == parent.Id)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ToListAsync();

        var model = new ParentDashboardViewModel
        {
            ParentFullName = parent.FullName
        };

        foreach (var child in children)
        {
            var childModel = new ParentChildHomeworkViewModel
            {
                StudentFullName = child.FullName,
                StudentNumber = child.StudentNumber ?? string.Empty,
                ClassName = child.ClassName
            };

            if (!string.IsNullOrWhiteSpace(child.ClassName))
            {
                var assignments = await _context.Assignments
                    .Include(assignment => assignment.Subject)
                    .Where(assignment => assignment.ClassName == child.ClassName)
                    .OrderBy(assignment => assignment.DueDate)
                    .ToListAsync();

                var assignmentIds = assignments.Select(assignment => assignment.Id).ToList();
                var submissions = await _context.Submissions
                    .Where(submission => submission.StudentId == child.Id && assignmentIds.Contains(submission.AssignmentId))
                    .ToDictionaryAsync(submission => submission.AssignmentId);

                childModel.Homeworks = assignments.Select(assignment =>
                {
                    submissions.TryGetValue(assignment.Id, out var submission);
                    return new ParentHomeworkItemViewModel
                    {
                        AssignmentId = assignment.Id,
                        Title = assignment.Title,
                        SubjectName = assignment.Subject.Name,
                        DueDate = assignment.DueDate,
                        IsExpired = DateTime.Now > assignment.DueDate,
                        SubmissionId = submission?.Id,
                        SubmittedAt = submission?.SubmittedAt,
                        Grade = submission?.Grade
                    };
                }).ToList();
            }

            model.Children.Add(childModel);
        }

        return View(model);
    }
}
