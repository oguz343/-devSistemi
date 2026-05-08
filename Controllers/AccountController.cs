using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.ViewModels.Account;

namespace SchoolHomeworkTracking.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(
        ApplicationDbContext context,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var signedInUser = await _userManager.GetUserAsync(User);
            if (signedInUser?.MustChangePassword == true)
            {
                return RedirectToAction(nameof(ChangePassword), new { returnUrl });
            }

            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var identifier = model.UserNameOrStudentNumber.Trim();
        var user = await _userManager.Users.FirstOrDefaultAsync(applicationUser => applicationUser.StudentNumber == identifier)
            ?? await _userManager.FindByNameAsync(identifier)
            ?? await _userManager.FindByEmailAsync(identifier);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Giriş bilgileri hatalıdır.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Hesabınız geçici olarak kilitlendi. Lütfen daha sonra tekrar deneyin."
                : "Giriş bilgileri hatalıdır.");
            return View(model);
        }

        if (user.MustChangePassword)
        {
            TempData["Success"] = "Güvenlik için yeni şifrenizi belirleyin. Bu işlemden sonra geçici şifre kullanılamaz.";
            return RedirectToAction(nameof(ChangePassword), new { returnUrl = model.ReturnUrl });
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToRoleDashboard();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var identifier = model.StudentNumber.Trim();
        var targetUser = await _context.Users
            .FirstOrDefaultAsync(user =>
                user.StudentNumber == identifier
                || user.UserName == identifier
                || user.Email == identifier);

        if (targetUser is not null)
        {
            var hasPendingRequest = await _context.PasswordResetRequests.AnyAsync(request =>
                request.StudentId == targetUser.Id && !request.IsCompleted);

            if (!hasPendingRequest)
            {
                _context.PasswordResetRequests.Add(new PasswordResetRequest
                {
                    StudentId = targetUser.Id,
                    RequestedAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
            }
        }

        TempData["Success"] = "Şifre talebiniz okul sistemine iletildi. Yönetici size tek kullanımlık geçici şifre verdiğinde giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> ChangePassword(string? returnUrl = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!user.MustChangePassword)
        {
            return RedirectToRoleDashboard();
        }

        return View(new ChangePasswordViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var changeResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!changeResult.Succeeded)
        {
            foreach (var error in changeResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        user.MustChangePassword = false;
        user.TemporaryPasswordIssuedAt = null;
        await _userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Şifreniz yenilendi. Artık kendi belirlediğiniz şifreyle giriş yapabilirsiniz.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToRoleDashboard();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "Çıkış yapıldı.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private IActionResult RedirectToRoleDashboard()
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return RedirectToAction("Dashboard", "Admin");
        }

        if (User.IsInRole(AppRoles.Teacher))
        {
            return RedirectToAction("Dashboard", "Teacher");
        }

        if (User.IsInRole(AppRoles.Student))
        {
            return RedirectToAction("Dashboard", "Student");
        }

        if (User.IsInRole(AppRoles.Parent))
        {
            return RedirectToAction("Dashboard", "Parent");
        }

        return RedirectToAction("Index", "Home");
    }
}
