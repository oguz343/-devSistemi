using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[ApiAuthorize]
[Route("api/lookups")]
public class ApiLookupsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiLookupsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("classes")]
    public IActionResult Classes()
    {
        return Ok(new
        {
            grades = SchoolClassOptions.Grades,
            branches = SchoolClassOptions.Branches,
            classes = SchoolClassOptions.Grades
                .SelectMany(grade => SchoolClassOptions.Branches.Select(branch => SchoolClassOptions.BuildClassName(grade, branch)))
        });
    }

    [HttpGet("subjects")]
    public async Task<IActionResult> Subjects()
    {
        var query = _context.Subjects.AsQueryable();

        if (User.IsInRole(AppRoles.Teacher))
        {
            var teacher = await _userManager.GetUserAsync(User);
            if (teacher?.BranchSubjectId is int branchSubjectId)
            {
                query = query.Where(subject => subject.Id == branchSubjectId);
            }
        }

        var subjects = await query
            .OrderBy(subject => subject.Name)
            .Select(subject => new
            {
                id = subject.Id,
                name = subject.Name
            })
            .ToListAsync();

        return Ok(subjects);
    }
}
