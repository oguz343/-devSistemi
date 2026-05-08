using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[ApiAuthorize(Roles = AppRoles.Admin)]
[Route("api/admin")]
public class ApiAdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiAdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("subjects")]
    public async Task<IActionResult> Subjects()
    {
        return Ok(await _context.Subjects
            .Include(subject => subject.Assignments)
            .Include(subject => subject.Teachers)
            .OrderBy(subject => subject.Name)
            .Select(subject => new
            {
                id = subject.Id,
                name = subject.Name,
                assignmentCount = subject.Assignments.Count,
                teacherCount = subject.Teachers.Count
            })
            .ToListAsync());
    }

    [HttpPost("subjects")]
    public async Task<IActionResult> CreateSubject(ApiSubjectRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Ders adi zorunludur." });
        }

        if (await _context.Subjects.AnyAsync(subject => subject.Name == name))
        {
            return BadRequest(new { message = "Bu ders zaten kayitlidir." });
        }

        var subject = new Subject { Name = name };
        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();

        return Ok(new { id = subject.Id, name = subject.Name, assignmentCount = 0, teacherCount = 0 });
    }

    [HttpPut("subjects/{id:int}")]
    public async Task<IActionResult> UpdateSubject(int id, ApiSubjectRequest request)
    {
        var subject = await _context.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound(new { message = "Ders bulunamadi." });
        }

        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Ders adi zorunludur." });
        }

        if (await _context.Subjects.AnyAsync(item => item.Id != id && item.Name == name))
        {
            return BadRequest(new { message = "Bu ders zaten kayitlidir." });
        }

        subject.Name = name;
        await _context.SaveChangesAsync();

        return Ok(new { id = subject.Id, name = subject.Name });
    }

    [HttpDelete("subjects/{id:int}")]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        var subject = await _context.Subjects
            .Include(item => item.Assignments)
            .Include(item => item.Teachers)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (subject is null)
        {
            return NotFound(new { message = "Ders bulunamadi." });
        }

        if (subject.Assignments.Any() || subject.Teachers.Any())
        {
            return BadRequest(new { message = "Bu ders kullanildigi icin silinemez." });
        }

        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Ders silindi." });
    }

    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers()
    {
        return Ok((await GetTeacherUsersAsync())
            .OrderBy(teacher => teacher.LastName)
            .ThenBy(teacher => teacher.FirstName)
            .Select(teacher => new
            {
                id = teacher.Id,
                fullName = teacher.FullName,
                firstName = teacher.FirstName,
                lastName = teacher.LastName,
                userName = teacher.UserName ?? string.Empty,
                email = teacher.Email ?? string.Empty,
                branchSubjectId = teacher.BranchSubjectId,
                branchSubjectName = teacher.BranchSubject?.Name ?? "Brans atanmadi",
                assignmentCount = teacher.AssignmentsCreated.Count
            })
            .ToList());
    }

    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher(ApiTeacherSaveRequest request)
    {
        var validationError = await ValidateTeacherRequestAsync(request, null, requirePassword: true);
        if (validationError is not null)
        {
            return validationError;
        }

        var teacher = new ApplicationUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            BranchSubjectId = request.BranchSubjectId,
            MustChangePassword = true,
            TemporaryPasswordIssuedAt = DateTime.Now
        };

        var createResult = await _userManager.CreateAsync(teacher, request.Password!.Trim());
        if (!createResult.Succeeded)
        {
            return IdentityBadRequest(createResult);
        }

        await _userManager.AddToRoleAsync(teacher, AppRoles.Teacher);
        return Ok(new { message = "Ogretmen olusturuldu.", id = teacher.Id });
    }

    [HttpPut("teachers/{id}")]
    public async Task<IActionResult> UpdateTeacher(string id, ApiTeacherSaveRequest request)
    {
        var teacher = await _userManager.FindByIdAsync(id);
        if (teacher is null || !await _userManager.IsInRoleAsync(teacher, AppRoles.Teacher))
        {
            return NotFound(new { message = "Ogretmen bulunamadi." });
        }

        var validationError = await ValidateTeacherRequestAsync(request, id, requirePassword: false);
        if (validationError is not null)
        {
            return validationError;
        }

        teacher.FirstName = request.FirstName.Trim();
        teacher.LastName = request.LastName.Trim();
        teacher.UserName = request.UserName.Trim();
        teacher.Email = request.Email.Trim();
        teacher.EmailConfirmed = true;
        teacher.BranchSubjectId = request.BranchSubjectId;

        var updateResult = await _userManager.UpdateAsync(teacher);
        if (!updateResult.Succeeded)
        {
            return IdentityBadRequest(updateResult);
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            var resetResult = await ResetUserPasswordAsync(teacher, request.Password.Trim());
            if (!resetResult.Succeeded)
            {
                return IdentityBadRequest(resetResult);
            }
        }

        return Ok(new { message = "Ogretmen guncellendi." });
    }

    [HttpGet("passwords")]
    public async Task<IActionResult> Passwords()
    {
        var pendingRequestUserIds = await _context.PasswordResetRequests
            .Where(request => !request.IsCompleted)
            .Select(request => request.StudentId)
            .ToListAsync();

        var pendingRequestSet = pendingRequestUserIds.ToHashSet(StringComparer.Ordinal);
        var users = await _context.Users
            .Include(user => user.Parent)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ToListAsync();

        var results = new List<object>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(AppRoles.Admin))
            {
                continue;
            }

            results.Add(new
            {
                id = user.Id,
                fullName = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName ?? string.Empty : user.FullName,
                userName = user.UserName ?? string.Empty,
                roleName = GetRoleDisplayName(roles.FirstOrDefault()),
                studentNumber = user.StudentNumber,
                className = user.ClassName,
                parentUserName = user.Parent?.UserName,
                mustChangePassword = user.MustChangePassword,
                hasPendingRequest = pendingRequestSet.Contains(user.Id),
                temporaryPasswordIssuedAt = user.TemporaryPasswordIssuedAt
            });
        }

        return Ok(results);
    }

    [HttpPost("passwords/{id}/reset")]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null || await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound(new { message = "Kullanici bulunamadi." });
        }

        var temporaryPassword = TemporaryPasswordGenerator.Create();
        var resetResult = await ResetUserPasswordAsync(user, temporaryPassword);
        if (!resetResult.Succeeded)
        {
            return IdentityBadRequest(resetResult);
        }

        await CompletePasswordRequestsAsync(user.Id);

        return Ok(new
        {
            message = "Gecici sifre olusturuldu. Kullanici ilk giriste yeni sifre belirlemeli.",
            temporaryPassword
        });
    }

    private async Task<IActionResult?> ValidateTeacherRequestAsync(
        ApiTeacherSaveRequest request,
        string? currentTeacherId,
        bool requirePassword)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName)
            || string.IsNullOrWhiteSpace(request.LastName)
            || string.IsNullOrWhiteSpace(request.UserName)
            || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Ad, soyad, kullanici adi ve e-posta zorunludur." });
        }

        if (requirePassword && string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Ilk sifre zorunludur." });
        }

        if (request.BranchSubjectId.HasValue
            && !await _context.Subjects.AnyAsync(subject => subject.Id == request.BranchSubjectId.Value))
        {
            return BadRequest(new { message = "Gecerli bir brans dersi secin." });
        }

        var normalizedUserName = _userManager.NormalizeName(request.UserName.Trim());
        var userNameOwner = await _context.Users.FirstOrDefaultAsync(user =>
            user.NormalizedUserName == normalizedUserName && user.Id != currentTeacherId);
        if (userNameOwner is not null)
        {
            return BadRequest(new { message = "Bu kullanici adi zaten kullaniliyor." });
        }

        return null;
    }

    private async Task<List<ApplicationUser>> GetTeacherUsersAsync()
    {
        var teacherIds = (await _userManager.GetUsersInRoleAsync(AppRoles.Teacher))
            .Select(user => user.Id)
            .ToList();

        if (!teacherIds.Any())
        {
            return new List<ApplicationUser>();
        }

        return await _context.Users
            .Include(user => user.BranchSubject)
            .Include(user => user.AssignmentsCreated)
            .Where(user => teacherIds.Contains(user.Id))
            .ToListAsync();
    }

    private async Task<IdentityResult> ResetUserPasswordAsync(ApplicationUser user, string temporaryPassword)
    {
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var passwordResult = await _userManager.ResetPasswordAsync(user, token, temporaryPassword);
        if (!passwordResult.Succeeded)
        {
            return passwordResult;
        }

        user.MustChangePassword = true;
        user.TemporaryPasswordIssuedAt = DateTime.Now;
        return await _userManager.UpdateAsync(user);
    }

    private async Task CompletePasswordRequestsAsync(string userId)
    {
        var adminId = _userManager.GetUserId(User);
        var requests = await _context.PasswordResetRequests
            .Where(request => request.StudentId == userId && !request.IsCompleted)
            .ToListAsync();

        foreach (var request in requests)
        {
            request.IsCompleted = true;
            request.CompletedAt = DateTime.Now;
            request.CompletedByAdminId = adminId;
        }

        if (requests.Any())
        {
            await _context.SaveChangesAsync();
        }
    }

    private BadRequestObjectResult IdentityBadRequest(IdentityResult result)
    {
        return BadRequest(new
        {
            message = "Islem tamamlanamadi.",
            errors = result.Errors.Select(error => error.Description)
        });
    }

    private static string GetRoleDisplayName(string? role)
    {
        return role switch
        {
            AppRoles.Teacher => "Ogretmen",
            AppRoles.Student => "Ogrenci",
            AppRoles.Parent => "Veli",
            _ => "Kullanici"
        };
    }
}

public record ApiSubjectRequest(string? Name);

public record ApiTeacherSaveRequest(
    string FirstName,
    string LastName,
    string UserName,
    string Email,
    string? Password,
    int? BranchSubjectId);
