using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Controllers;

public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account");
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction("Login", "Account");
        }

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

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
