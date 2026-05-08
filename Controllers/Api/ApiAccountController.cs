using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[Route("api/account")]
public class ApiAccountController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly JwtTokenService _jwtTokenService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiAccountController(
        ApplicationDbContext context,
        JwtTokenService jwtTokenService,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(ApiLoginRequest request)
    {
        var identifier = request.UserNameOrStudentNumber?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Kullanıcı adı ve şifre zorunludur." });
        }
        var user = await _userManager.Users.FirstOrDefaultAsync(applicationUser => applicationUser.StudentNumber == identifier)
            ?? await _userManager.FindByNameAsync(identifier)
            ?? await _userManager.FindByEmailAsync(identifier);

        if (user is null)
        {
            return Unauthorized(new { message = "Giriş bilgileri hatalıdır." });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return Unauthorized(new
            {
                message = result.IsLockedOut
                    ? "Hesabınız geçici olarak kilitlendi. Lütfen daha sonra tekrar deneyin."
                    : "Giriş bilgileri hatalıdır."
            });
        }

        await _signInManager.SignInAsync(user, isPersistent: true);
        return Ok(await BuildAuthResponseAsync(user));
    }

    [HttpGet("me")]
    [ApiAuthorize]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        return user is null ? Unauthorized() : Ok(await BuildProfileAsync(user));
    }

    [HttpPost("change-password")]
    [ApiAuthorize]
    public async Task<IActionResult> ChangePassword(ApiChangePasswordRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(new { message = "Mevcut şifre ve yeni şifre zorunludur." });
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Şifre değiştirilemedi.",
                errors = result.Errors.Select(error => error.Description)
            });
        }

        user.MustChangePassword = false;
        user.TemporaryPasswordIssuedAt = null;
        await _userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        return Ok(await BuildAuthResponseAsync(user));
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ApiForgotPasswordRequest request)
    {
        var identifier = request.Identifier?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return BadRequest(new { message = "Kullanıcı bilgisi zorunludur." });
        }

        var targetUser = await _context.Users.FirstOrDefaultAsync(user =>
            user.StudentNumber == identifier
            || user.UserName == identifier
            || user.Email == identifier);

        if (targetUser is not null)
        {
            var hasPendingRequest = await _context.PasswordResetRequests.AnyAsync(resetRequest =>
                resetRequest.StudentId == targetUser.Id && !resetRequest.IsCompleted);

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

        return Ok(new { message = "Şifre talebiniz okul sistemine iletildi." });
    }

    [HttpPost("logout")]
    [ApiAuthorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Ok(new { message = "Çıkış yapıldı." });
    }

    private async Task<object> BuildProfileAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new
        {
            id = user.Id,
            fullName = user.FullName,
            userName = user.UserName,
            studentNumber = user.StudentNumber,
            className = user.ClassName,
            roles,
            defaultRoute = GetDefaultRoute(roles.FirstOrDefault()),
            requiresPasswordChange = user.MustChangePassword
        };
    }

    private async Task<object> BuildAuthResponseAsync(ApplicationUser user)
    {
        var profile = await BuildProfileAsync(user);
        var token = await _jwtTokenService.CreateTokenAsync(user);

        return new
        {
            profile,
            accessToken = token.AccessToken,
            expiresAt = token.ExpiresAt
        };
    }

    private static string GetDefaultRoute(string? role)
    {
        return role switch
        {
            AppRoles.Admin => "/Admin/Dashboard",
            AppRoles.Teacher => "/Teacher/Dashboard",
            AppRoles.Student => "/Student/Dashboard",
            AppRoles.Parent => "/Parent/Dashboard",
            _ => "/"
        };
    }
}

public record ApiLoginRequest(string UserNameOrStudentNumber, string Password);

public record ApiChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ApiForgotPasswordRequest(string Identifier);
