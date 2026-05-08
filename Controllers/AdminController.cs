using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;
using SchoolHomeworkTracking.ViewModels.Admin;

namespace SchoolHomeworkTracking.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var teachers = await GetTeacherUsersAsync();

        var model = new AdminDashboardViewModel
        {
            SubjectCount = await _context.Subjects.CountAsync(),
            TeacherCount = teachers.Count,
            StudentCount = await _context.Users.CountAsync(user => user.StudentNumber != null),
            PendingPasswordRequestCount = await _context.PasswordResetRequests.CountAsync(request => !request.IsCompleted),
            RecentTeachers = teachers
                .OrderBy(teacher => teacher.LastName)
                .ThenBy(teacher => teacher.FirstName)
                .Take(5)
                .Select(teacher => new TeacherListItemViewModel
                {
                    Id = teacher.Id,
                    FullName = teacher.FullName,
                    UserName = teacher.UserName ?? string.Empty,
                    Email = teacher.Email ?? string.Empty,
                    BranchSubjectName = teacher.BranchSubject?.Name ?? "Branş atanmadı",
                    AssignmentCount = teacher.AssignmentsCreated.Count
                })
                .ToList()
        };

        return View(model);
    }

    public async Task<IActionResult> Subjects()
    {
        var subjects = await _context.Subjects
            .Include(subject => subject.Assignments)
            .Include(subject => subject.Teachers)
            .OrderBy(subject => subject.Name)
            .Select(subject => new SubjectListItemViewModel
            {
                Id = subject.Id,
                Name = subject.Name,
                AssignmentCount = subject.Assignments.Count,
                TeacherCount = subject.Teachers.Count
            })
            .ToListAsync();

        return View(subjects);
    }

    [HttpGet]
    public IActionResult CreateSubject()
    {
        return View(new SubjectFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSubject(SubjectFormViewModel model)
    {
        if (await _context.Subjects.AnyAsync(subject => subject.Name == model.Name.Trim()))
        {
            ModelState.AddModelError(nameof(model.Name), "Bu ders zaten kayıtlıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Subjects.Add(new Subject { Name = model.Name.Trim() });
        await _context.SaveChangesAsync();

        TempData["Success"] = "Ders başarıyla eklendi.";
        return RedirectToAction(nameof(Subjects));
    }

    [HttpGet]
    public async Task<IActionResult> EditSubject(int id)
    {
        var subject = await _context.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        return View(new SubjectFormViewModel
        {
            Id = subject.Id,
            Name = subject.Name
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSubject(SubjectFormViewModel model)
    {
        var subject = await _context.Subjects.FindAsync(model.Id);
        if (subject is null)
        {
            return NotFound();
        }

        var trimmedName = model.Name.Trim();
        if (await _context.Subjects.AnyAsync(item => item.Id != model.Id && item.Name == trimmedName))
        {
            ModelState.AddModelError(nameof(model.Name), "Bu ders zaten kayıtlıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        subject.Name = trimmedName;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Ders başarıyla güncellendi.";
        return RedirectToAction(nameof(Subjects));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        var subject = await _context.Subjects
            .Include(item => item.Assignments)
            .Include(item => item.Teachers)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (subject is null)
        {
            return NotFound();
        }

        if (subject.Assignments.Any() || subject.Teachers.Any())
        {
            TempData["Error"] = "Bu ders ödevlerde veya öğretmen branşlarında kullanıldığı için silinemez.";
            return RedirectToAction(nameof(Subjects));
        }

        _context.Subjects.Remove(subject);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Ders silindi.";
        return RedirectToAction(nameof(Subjects));
    }

    public async Task<IActionResult> Teachers()
    {
        var teachers = await GetTeacherUsersAsync();
        var model = teachers
            .OrderBy(teacher => teacher.LastName)
            .ThenBy(teacher => teacher.FirstName)
            .Select(teacher => new TeacherListItemViewModel
            {
                Id = teacher.Id,
                FullName = teacher.FullName,
                UserName = teacher.UserName ?? string.Empty,
                Email = teacher.Email ?? string.Empty,
                BranchSubjectName = teacher.BranchSubject?.Name ?? "Branş atanmadı",
                AssignmentCount = teacher.AssignmentsCreated.Count
            })
            .ToList();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CreateTeacher()
    {
        var model = new CreateTeacherViewModel();
        model.Subjects = await GetSubjectSelectListAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTeacher(CreateTeacherViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync();

        if (model.BranchSubjectId.HasValue && !await _context.Subjects.AnyAsync(subject => subject.Id == model.BranchSubjectId.Value))
        {
            ModelState.AddModelError(nameof(model.BranchSubjectId), "Geçerli bir branş dersi seçin.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var teacher = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            BranchSubjectId = model.BranchSubjectId,
            MustChangePassword = true,
            TemporaryPasswordIssuedAt = DateTime.Now
        };

        var createResult = await _userManager.CreateAsync(teacher, model.Password);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            return View(model);
        }

        await _userManager.AddToRoleAsync(teacher, AppRoles.Teacher);

        TempData["Success"] = "Öğretmen hesabı oluşturuldu. Verilen ilk şifre tek kullanımlıktır; öğretmen ilk girişte kendi şifresini belirleyecek.";
        return RedirectToAction(nameof(Teachers));
    }

    [HttpGet]
    public async Task<IActionResult> EditTeacher(string id)
    {
        var teacher = await _context.Users
            .Include(user => user.BranchSubject)
            .FirstOrDefaultAsync(user => user.Id == id);

        if (teacher is null || !await _userManager.IsInRoleAsync(teacher, AppRoles.Teacher))
        {
            return NotFound();
        }

        var model = new EditTeacherViewModel
        {
            Id = teacher.Id,
            FirstName = teacher.FirstName,
            LastName = teacher.LastName,
            UserName = teacher.UserName ?? string.Empty,
            Email = teacher.Email ?? string.Empty,
            BranchSubjectId = teacher.BranchSubjectId,
            Subjects = await GetSubjectSelectListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTeacher(EditTeacherViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync();

        var teacher = await _userManager.FindByIdAsync(model.Id);
        if (teacher is null || !await _userManager.IsInRoleAsync(teacher, AppRoles.Teacher))
        {
            return NotFound();
        }

        if (model.BranchSubjectId.HasValue && !await _context.Subjects.AnyAsync(subject => subject.Id == model.BranchSubjectId.Value))
        {
            ModelState.AddModelError(nameof(model.BranchSubjectId), "Geçerli bir branş dersi seçin.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        teacher.FirstName = model.FirstName.Trim();
        teacher.LastName = model.LastName.Trim();
        teacher.UserName = model.UserName.Trim();
        teacher.Email = model.Email.Trim();
        teacher.EmailConfirmed = true;
        teacher.BranchSubjectId = model.BranchSubjectId;

        var updateResult = await _userManager.UpdateAsync(teacher);
        if (!updateResult.Succeeded)
        {
            AddIdentityErrors(updateResult);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(teacher);
            var passwordResult = await _userManager.ResetPasswordAsync(teacher, token, model.NewPassword);
            if (!passwordResult.Succeeded)
            {
                AddIdentityErrors(passwordResult);
                return View(model);
            }

            teacher.MustChangePassword = true;
            teacher.TemporaryPasswordIssuedAt = DateTime.Now;
            await _userManager.UpdateAsync(teacher);
        }

        TempData["Success"] = "Öğretmen bilgileri güncellendi.";
        return RedirectToAction(nameof(Teachers));
    }

    public async Task<IActionResult> Passwords()
    {
        return View(await BuildPasswordManagementModelAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetUserPassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null || await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound();
        }

        var temporaryPassword = TemporaryPasswordGenerator.Create();
        var resetResult = await ResetUserPasswordAsync(user, temporaryPassword);
        if (!resetResult.Succeeded)
        {
            AddIdentityErrors(resetResult);
            return View("Passwords", await BuildPasswordManagementModelAsync());
        }

        await CompletePasswordRequestsAsync(user.Id);

        TempData["Success"] = $"{user.FullName} için tek kullanımlık geçici şifre: {temporaryPassword}. Kullanıcı ilk girişte kendi yeni şifresini oluşturmak zorundadır.";
        return RedirectToAction(nameof(Passwords));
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

    private async Task<IEnumerable<SelectListItem>> GetSubjectSelectListAsync()
    {
        return await _context.Subjects
            .OrderBy(subject => subject.Name)
            .Select(subject => new SelectListItem
            {
                Value = subject.Id.ToString(CultureInfo.InvariantCulture),
                Text = subject.Name
            })
            .ToListAsync();
    }

    private async Task<PasswordManagementViewModel> BuildPasswordManagementModelAsync()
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

        var model = new PasswordManagementViewModel();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(AppRoles.Admin))
            {
                continue;
            }

            model.Users.Add(new UserPasswordListItemViewModel
            {
                Id = user.Id,
                FullName = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName ?? string.Empty : user.FullName,
                UserName = user.UserName ?? string.Empty,
                RoleName = GetRoleDisplayName(roles.FirstOrDefault()),
                StudentNumber = user.StudentNumber,
                ClassName = user.ClassName,
                ParentUserName = user.Parent?.UserName,
                MustChangePassword = user.MustChangePassword,
                HasPendingRequest = pendingRequestSet.Contains(user.Id),
                TemporaryPasswordIssuedAt = user.TemporaryPasswordIssuedAt
            });
        }

        return model;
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

    private static string GetRoleDisplayName(string? role)
    {
        return role switch
        {
            AppRoles.Teacher => "Öğretmen",
            AppRoles.Student => "Öğrenci",
            AppRoles.Parent => "Veli",
            _ => "Kullanıcı"
        };
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
