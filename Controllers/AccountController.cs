using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.ViewModels.Account;

namespace SchoolHomeworkTracking.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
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
