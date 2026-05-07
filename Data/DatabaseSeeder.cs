using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Models;

namespace SchoolHomeworkTracking.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var scopedServices = scope.ServiceProvider;
        var environment = scopedServices.GetRequiredService<IWebHostEnvironment>();
        var context = scopedServices.GetRequiredService<ApplicationDbContext>();
        var roleManager = scopedServices.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scopedServices.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.EnsureCreatedAsync();
        EnsureUploadFolders(environment);
        await SeedRolesAsync(roleManager);
        await SeedSubjectsAsync(context);
        await SeedTeacherAsync(userManager, configuration);
        await RepairSeedTextAsync(context, userManager, configuration);
    }

    private static void EnsureUploadFolders(IWebHostEnvironment environment)
    {
        var webRootPath = environment.WebRootPath
            ?? Path.Combine(environment.ContentRootPath, "wwwroot");

        Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "assignments"));
        Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "submissions"));
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedSubjectsAsync(ApplicationDbContext context)
    {
        var subjectNames = new[]
        {
            "Matematik",
            "Türkçe",
            "Fizik",
            "Kimya",
            "Biyoloji",
            "Tarih",
            "Coğrafya",
            "İngilizce",
            "Din Kültürü ve Ahlak Bilgisi",
            "Bilişim Teknolojileri"
        };

        foreach (var subjectName in subjectNames)
        {
            if (!await context.Subjects.AnyAsync(subject => subject.Name == subjectName))
            {
                context.Subjects.Add(new Subject { Name = subjectName });
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedTeacherAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var userName = configuration["SeedTeacher:UserName"] ?? "ogretmen";
        var email = configuration["SeedTeacher:Email"] ?? "ogretmen@okul.local";
        var password = configuration["SeedTeacher:Password"] ?? "Ogretmen123!";
        var firstName = configuration["SeedTeacher:FirstName"] ?? "Sistem";
        var lastName = configuration["SeedTeacher:LastName"] ?? "Öğretmeni";

        var teacher = await userManager.FindByNameAsync(userName);
        if (teacher is null)
        {
            teacher = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };

            var createResult = await userManager.CreateAsync(teacher, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException("Varsayılan öğretmen hesabı oluşturulamadı.");
            }
        }

        if (!await userManager.IsInRoleAsync(teacher, AppRoles.Teacher))
        {
            await userManager.AddToRoleAsync(teacher, AppRoles.Teacher);
        }
    }

    private static async Task RepairSeedTextAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var subjectNameFixes = new Dictionary<string, string>
        {
            ["T\u00c3\u00bcrk\u00c3\u00a7e"] = "Türkçe",
            ["Co\u00c4\u0178rafya"] = "Coğrafya",
            ["\u00c4\u00b0ngilizce"] = "İngilizce",
            ["Din K\u00c3\u00bclt\u00c3\u00bcr\u00c3\u00bc ve Ahlak Bilgisi"] = "Din Kültürü ve Ahlak Bilgisi",
            ["Bili\u00c5\u0178im Teknolojileri"] = "Bilişim Teknolojileri"
        };

        var subjectsChanged = false;
        foreach (var subjectNameFix in subjectNameFixes)
        {
            var incorrectSubject = await context.Subjects.FirstOrDefaultAsync(subject => subject.Name == subjectNameFix.Key);
            if (incorrectSubject is null)
            {
                continue;
            }

            var correctSubjectExists = await context.Subjects.AnyAsync(subject => subject.Name == subjectNameFix.Value);
            if (correctSubjectExists)
            {
                var correctSubject = await context.Subjects.FirstAsync(subject => subject.Name == subjectNameFix.Value);
                var assignments = await context.Assignments
                    .Where(assignment => assignment.SubjectId == incorrectSubject.Id)
                    .ToListAsync();

                foreach (var assignment in assignments)
                {
                    assignment.SubjectId = correctSubject.Id;
                }

                context.Subjects.Remove(incorrectSubject);
            }
            else
            {
                incorrectSubject.Name = subjectNameFix.Value;
            }

            subjectsChanged = true;
        }

        if (subjectsChanged)
        {
            await context.SaveChangesAsync();
        }

        var userName = configuration["SeedTeacher:UserName"] ?? "ogretmen";
        var teacher = await userManager.FindByNameAsync(userName);
        if (teacher is not null && teacher.LastName == "\u00c3\u2013\u00c4\u0178retmeni")
        {
            teacher.LastName = "Öğretmeni";
            await userManager.UpdateAsync(teacher);
        }
    }
}
