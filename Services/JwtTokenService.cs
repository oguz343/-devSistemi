using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Services;

public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAt);

public sealed class JwtTokenService
{
    private readonly IConfiguration _configuration;
    private readonly UserManager<ApplicationUser> _userManager;

    public JwtTokenService(IConfiguration configuration, UserManager<ApplicationUser> userManager)
    {
        _configuration = configuration;
        _userManager = userManager;
    }

    public async Task<JwtTokenResult> CreateTokenAsync(ApplicationUser user)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "SchoolHomeworkTracking";
        var audience = _configuration["Jwt:Audience"] ?? "SchoolHomeworkTrackingFlutter";
        var key = _configuration["Jwt:Key"] ?? "dev-only-school-homework-flutter-token-key-change-in-production";
        var expiresHours = _configuration.GetValue("Jwt:ExpiresHours", 12);
        var expiresAt = DateTime.UtcNow.AddHours(Math.Clamp(expiresHours, 1, 168));
        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new("full_name", user.FullName),
            new("student_number", user.StudentNumber ?? string.Empty),
            new("class_name", user.ClassName ?? string.Empty)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtTokenResult(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
