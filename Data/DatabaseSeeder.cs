using System.Data;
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
        await EnsureSchemaAsync(context);
        EnsureUploadFolders(environment);
        await SeedRolesAsync(roleManager);
        await SeedSubjectsAsync(context);
        await SeedAdminAsync(userManager, configuration);
        await SeedTeacherAsync(context, userManager, configuration);
        await RepairSeedTextAsync(context, userManager, configuration);
    }

    private static async Task EnsureSchemaAsync(ApplicationDbContext context)
    {
        await EnsureColumnAsync(context, "AspNetUsers", "BranchSubjectId", "INTEGER NULL");
        await EnsureColumnAsync(context, "AspNetUsers", "MustChangePassword", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(context, "AspNetUsers", "TemporaryPasswordIssuedAt", "TEXT NULL");

        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "PasswordResetRequests" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PasswordResetRequests" PRIMARY KEY AUTOINCREMENT,
                "StudentId" TEXT NOT NULL,
                "RequestedAt" TEXT NOT NULL,
                "IsCompleted" INTEGER NOT NULL DEFAULT 0,
                "CompletedAt" TEXT NULL,
                "CompletedByTeacherId" TEXT NULL,
                "CompletedByAdminId" TEXT NULL,
                CONSTRAINT "FK_PasswordResetRequests_AspNetUsers_StudentId"
                    FOREIGN KEY ("StudentId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
                CONSTRAINT "FK_PasswordResetRequests_AspNetUsers_CompletedByTeacherId"
                    FOREIGN KEY ("CompletedByTeacherId") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL,
                CONSTRAINT "FK_PasswordResetRequests_AspNetUsers_CompletedByAdminId"
                    FOREIGN KEY ("CompletedByAdminId") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL
            );
            """);

        await EnsureColumnAsync(context, "PasswordResetRequests", "CompletedByAdminId", "TEXT NULL");

        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "Announcements" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Announcements" PRIMARY KEY AUTOINCREMENT,
                "TeacherId" TEXT NOT NULL,
                "ClassName" TEXT NOT NULL,
                "Message" TEXT NOT NULL,
                "CreatedAt" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL DEFAULT 1,
                CONSTRAINT "FK_Announcements_AspNetUsers_TeacherId"
                    FOREIGN KEY ("TeacherId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
            );
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_AspNetUsers_BranchSubjectId"
            ON "AspNetUsers" ("BranchSubjectId");
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_PasswordResetRequests_StudentId"
            ON "PasswordResetRequests" ("StudentId");
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_PasswordResetRequests_IsCompleted"
            ON "PasswordResetRequests" ("IsCompleted");
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_PasswordResetRequests_CompletedByAdminId"
            ON "PasswordResetRequests" ("CompletedByAdminId");
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_Announcements_ClassName"
            ON "Announcements" ("ClassName");
            """);

        await context.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_Announcements_IsActive"
            ON "Announcements" ("IsActive");
            """);
    }

    private static async Task EnsureColumnAsync(
        ApplicationDbContext context,
        string tableName,
        string columnName,
        string columnDefinition)
    {
        var connection = context.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;

        if (shouldCloseConnection)
        {
            await connection.OpenAsync();
        }

        try
        {
            using var readCommand = connection.CreateCommand();
            readCommand.CommandText = $"PRAGMA table_info(\"{tableName}\");";

            var columnExists = false;
            using (var reader = await readCommand.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        columnExists = true;
                        break;
                    }
                }
            }

            if (!columnExists)
            {
                using var alterCommand = connection.CreateCommand();
                alterCommand.CommandText = $"ALTER TABLE \"{tableName}\" ADD COLUMN \"{columnName}\" {columnDefinition};";
                await alterCommand.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            if (shouldCloseConnection)
            {
                await connection.CloseAsync();
            }
        }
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

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var userName = configuration["SeedAdmin:UserName"] ?? "yonetici";
        var email = configuration["SeedAdmin:Email"] ?? "yonetici@okul.local";
        var password = configuration["SeedAdmin:Password"] ?? "Yonetici123!";
        var firstName = configuration["SeedAdmin:FirstName"] ?? "Okul";
        var lastName = configuration["SeedAdmin:LastName"] ?? "Yöneticisi";

        var admin = await userManager.FindByNameAsync(userName);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };

            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException("Varsayılan yönetici hesabı oluşturulamadı.");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }

    private static async Task SeedTeacherAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var userName = configuration["SeedTeacher:UserName"] ?? "ogretmen";
        var email = configuration["SeedTeacher:Email"] ?? "ogretmen@okul.local";
        var password = configuration["SeedTeacher:Password"] ?? "Ogretmen123!";
        var firstName = configuration["SeedTeacher:FirstName"] ?? "Sistem";
        var lastName = configuration["SeedTeacher:LastName"] ?? "Öğretmeni";
        var defaultBranchSubjectId = await context.Subjects
            .Where(subject => subject.Name == "Matematik")
            .Select(subject => (int?)subject.Id)
            .FirstOrDefaultAsync();

        var teacher = await userManager.FindByNameAsync(userName);
        if (teacher is null)
        {
            teacher = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                BranchSubjectId = defaultBranchSubjectId
            };

            var createResult = await userManager.CreateAsync(teacher, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException("Varsayılan öğretmen hesabı oluşturulamadı.");
            }
        }
        else if (teacher.BranchSubjectId is null && defaultBranchSubjectId.HasValue)
        {
            teacher.BranchSubjectId = defaultBranchSubjectId;
            await userManager.UpdateAsync(teacher);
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

            var correctSubject = await context.Subjects.FirstOrDefaultAsync(subject => subject.Name == subjectNameFix.Value);
            if (correctSubject is not null)
            {
                var assignments = await context.Assignments
                    .Where(assignment => assignment.SubjectId == incorrectSubject.Id)
                    .ToListAsync();

                foreach (var assignment in assignments)
                {
                    assignment.SubjectId = correctSubject.Id;
                }

                var teachers = await context.Users
                    .Where(user => user.BranchSubjectId == incorrectSubject.Id)
                    .ToListAsync();

                foreach (var teacher in teachers)
                {
                    teacher.BranchSubjectId = correctSubject.Id;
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

        var seedTeacherUserName = configuration["SeedTeacher:UserName"] ?? "ogretmen";
        var seedTeacher = await userManager.FindByNameAsync(seedTeacherUserName);
        if (seedTeacher is not null && seedTeacher.LastName is "\u00c3\u2013\u00c4\u0178retmeni" or "\u00c3\u2013ğretmeni")
        {
            seedTeacher.LastName = configuration["SeedTeacher:LastName"] ?? "Öğretmeni";
            await userManager.UpdateAsync(seedTeacher);
        }
    }
}
