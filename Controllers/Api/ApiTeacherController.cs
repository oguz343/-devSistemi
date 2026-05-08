using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;

namespace SchoolHomeworkTracking.Controllers.Api;

[ApiController]
[ApiAuthorize(Roles = AppRoles.Teacher)]
[Route("api/teacher")]
public class ApiTeacherController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiTeacherController(
        ApplicationDbContext context,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> Assignments()
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        return Ok(await _context.Assignments
            .Where(assignment => assignment.TeacherId == teacherId)
            .Include(assignment => assignment.Subject)
            .Include(assignment => assignment.Submissions)
            .OrderByDescending(assignment => assignment.CreatedAt)
            .Select(assignment => new
            {
                id = assignment.Id,
                title = assignment.Title,
                description = assignment.Description,
                subjectId = assignment.SubjectId,
                subjectName = assignment.Subject.Name,
                className = assignment.ClassName,
                dueDate = assignment.DueDate,
                createdAt = assignment.CreatedAt,
                submissionCount = assignment.Submissions.Count,
                assignmentOriginalFileName = assignment.AssignmentOriginalFileName,
                hasFile = assignment.AssignmentFilePath != null
            })
            .ToListAsync());
    }

    [HttpGet("assignments/{id:int}")]
    public async Task<IActionResult> AssignmentDetails(int id)
    {
        var details = await BuildAssignmentDetailsAsync(id);
        return details is null ? NotFound(new { message = "Ödev bulunamadı." }) : Ok(details);
    }

    [HttpPost("assignments")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> CreateAssignment([FromForm] ApiAssignmentSaveRequest request)
    {
        var validationError = await ValidateAssignmentRequestAsync(request);
        if (validationError is not null)
        {
            return validationError;
        }

        StoredFile? storedFile = null;
        try
        {
            if (request.AssignmentFile is not null)
            {
                storedFile = await _fileStorageService.SaveAssignmentFileAsync(request.AssignmentFile);
            }
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }

        var assignment = new Assignment
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            SubjectId = request.SubjectId!.Value,
            ClassName = BuildClassName(request),
            DueDate = request.DueDate!.Value,
            AssignmentFilePath = storedFile?.RelativePath,
            AssignmentOriginalFileName = storedFile?.OriginalFileName,
            TeacherId = _userManager.GetUserId(User) ?? string.Empty,
            CreatedAt = DateTime.Now
        };

        _context.Assignments.Add(assignment);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Ödev oluşturuldu.", id = assignment.Id });
    }

    [HttpPut("assignments/{id:int}")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> UpdateAssignment(int id, [FromForm] ApiAssignmentSaveRequest request)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments.FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);
        if (assignment is null)
        {
            return NotFound(new { message = "Ödev bulunamadı." });
        }

        var validationError = await ValidateAssignmentRequestAsync(request);
        if (validationError is not null)
        {
            return validationError;
        }

        StoredFile? storedFile = null;
        try
        {
            if (request.AssignmentFile is not null)
            {
                storedFile = await _fileStorageService.SaveAssignmentFileAsync(request.AssignmentFile);
            }
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }

        if (storedFile is not null)
        {
            _fileStorageService.DeleteIfExists(assignment.AssignmentFilePath);
            assignment.AssignmentFilePath = storedFile.RelativePath;
            assignment.AssignmentOriginalFileName = storedFile.OriginalFileName;
        }

        assignment.Title = request.Title.Trim();
        assignment.Description = request.Description?.Trim();
        assignment.SubjectId = request.SubjectId!.Value;
        assignment.ClassName = BuildClassName(request);
        assignment.DueDate = request.DueDate!.Value;
        assignment.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Ödev güncellendi." });
    }

    [HttpDelete("assignments/{id:int}")]
    public async Task<IActionResult> DeleteAssignment(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments
            .Include(item => item.Submissions)
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (assignment is null)
        {
            return NotFound(new { message = "Ödev bulunamadı." });
        }

        _fileStorageService.DeleteIfExists(assignment.AssignmentFilePath);
        foreach (var submission in assignment.Submissions)
        {
            _fileStorageService.DeleteIfExists(submission.FilePath);
        }

        _context.Assignments.Remove(assignment);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Ödev silindi." });
    }

    [HttpPost("submissions/{submissionId:int}/grade")]
    public async Task<IActionResult> GradeSubmission(int submissionId, ApiGradeSubmissionRequest request)
    {
        if (!TryParseGrade(request.Grade, out var parsedGrade) || parsedGrade < 0 || parsedGrade > 100)
        {
            return BadRequest(new { message = "Not 0 ile 100 arasinda olmalidir." });
        }

        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var submission = await _context.Submissions
            .Include(item => item.Assignment)
            .FirstOrDefaultAsync(item => item.Id == submissionId && item.Assignment.TeacherId == teacherId);

        if (submission is null)
        {
            return NotFound(new { message = "Teslim bulunamadı." });
        }

        submission.Grade = Math.Round(parsedGrade, 2);
        submission.TeacherFeedback = request.TeacherFeedback?.Trim();
        await _context.SaveChangesAsync();

        return Ok(new { message = "Not kaydedildi." });
    }

    [HttpGet("students")]
    public async Task<IActionResult> Students()
    {
        return Ok(await _context.Users
            .Include(user => user.Parent)
            .Where(user => user.StudentNumber != null)
            .OrderBy(user => user.ClassName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new
            {
                id = user.Id,
                fullName = user.FullName,
                firstName = user.FirstName,
                lastName = user.LastName,
                studentNumber = user.StudentNumber,
                className = user.ClassName,
                parentFullName = user.Parent != null ? user.Parent.FullName : string.Empty,
                parentUserName = user.Parent != null ? user.Parent.UserName : string.Empty,
                mustChangePassword = user.MustChangePassword
            })
            .ToListAsync());
    }

    [HttpPost("students")]
    public async Task<IActionResult> CreateStudent(ApiCreateStudentRequest request)
    {
        if (!IsValidClass(request.Grade, request.Branch))
        {
            return BadRequest(new { message = "Geçerli sınıf ve şube seçin." });
        }

        var result = await CreateStudentWithParentAsync(
            0,
            request.FirstName,
            request.LastName,
            request.StudentNumber,
            request.Password ?? string.Empty,
            request.ParentName ?? string.Empty,
            SchoolClassOptions.BuildClassName(request.Grade, request.Branch));

        if (!result.IsSuccess)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    [HttpPost("students/{id}/reset-password")]
    public async Task<IActionResult> ResetStudentPassword(string id)
    {
        var student = await _context.Users.FirstOrDefaultAsync(user =>
            user.Id == id && user.StudentNumber != null);
        if (student is null)
        {
            return NotFound(new { message = "Öğrenci bulunamadı." });
        }

        var temporaryPassword = TemporaryPasswordGenerator.Create();
        var resetResult = await ResetUserPasswordAsync(student, temporaryPassword);
        if (!resetResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "Öğrenci şifresi sıfırlanamadı.",
                errors = resetResult.Errors.Select(error => error.Description)
            });
        }

        await CompletePasswordRequestsAsync(student.Id);
        return Ok(new
        {
            message = "Öğrenci için geçici şifre oluşturuldu.",
            temporaryPassword
        });
    }

    [HttpPost("students/{id}/parent/reset-password")]
    public async Task<IActionResult> ResetParentPassword(string id)
    {
        var student = await _context.Users
            .Include(user => user.Parent)
            .FirstOrDefaultAsync(user => user.Id == id && user.StudentNumber != null);
        if (student?.Parent is null)
        {
            return NotFound(new { message = "Veli hesabı bulunamadı." });
        }

        var temporaryPassword = TemporaryPasswordGenerator.Create();
        var resetResult = await ResetUserPasswordAsync(student.Parent, temporaryPassword);
        if (!resetResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "Veli şifresi sıfırlanamadı.",
                errors = resetResult.Errors.Select(error => error.Description)
            });
        }

        return Ok(new
        {
            message = "Veli için geçici şifre oluşturuldu.",
            parentUserName = student.Parent.UserName,
            temporaryPassword
        });
    }

    [HttpPost("students/import")]
    [RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> ImportStudents([FromForm] ApiImportStudentsRequest request)
    {
        if (request.ExcelFile is null)
        {
            return BadRequest(new { message = "Excel dosyası zorunludur." });
        }

        if (!IsValidClass(request.Grade, request.Branch))
        {
            return BadRequest(new { message = "Geçerli sınıf ve şube seçin." });
        }

        var results = new List<object>();
        try
        {
            await using var stream = request.ExcelFile.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet is null || worksheet.RangeUsed() is null)
            {
                throw new FormatException();
            }

            var layout = BuildStudentImportLayout(worksheet);
            var defaultClassName = SchoolClassOptions.BuildClassName(request.Grade, request.Branch);

            foreach (var row in worksheet.RowsUsed().Where(row => row.RowNumber() >= layout.FirstDataRowNumber))
            {
                var firstName = GetCellValue(row, layout.FirstNameColumn);
                var lastName = GetCellValue(row, layout.LastNameColumn);
                if (layout.FullNameColumn.HasValue
                    && (layout.FirstNameColumn == layout.FullNameColumn.Value
                        || layout.LastNameColumn == layout.FullNameColumn.Value
                        || string.IsNullOrWhiteSpace(firstName)
                        || string.IsNullOrWhiteSpace(lastName)))
                {
                    var fullNameParts = SplitFullName(GetCellValue(row, layout.FullNameColumn.Value));
                    firstName = layout.FirstNameColumn == layout.FullNameColumn.Value || string.IsNullOrWhiteSpace(firstName)
                        ? fullNameParts.firstName
                        : firstName;
                    lastName = layout.LastNameColumn == layout.FullNameColumn.Value || string.IsNullOrWhiteSpace(lastName)
                        ? fullNameParts.lastName
                        : lastName;
                }

                var studentNumber = NormalizeStudentNumber(GetCellValue(row, layout.StudentNumberColumn));
                var excelGrade = GetOptionalCellValue(row, layout.GradeColumn);
                var excelBranch = GetOptionalCellValue(row, layout.BranchColumn);
                var rowClassName = defaultClassName;

                if (IsValidClass(excelGrade, excelBranch))
                {
                    rowClassName = SchoolClassOptions.BuildClassName(excelGrade.Trim(), excelBranch.Trim());
                }

                if (IsStudentImportRowEmpty(firstName, lastName, studentNumber))
                {
                    continue;
                }

                results.Add(await CreateStudentWithParentAsync(
                    row.RowNumber(),
                    firstName,
                    lastName,
                    studentNumber,
                    string.Empty,
                    string.Empty,
                    rowClassName));
            }
        }
        catch (FormatException)
        {
            return BadRequest(new { message = "Excel dosyasında öğrenci bilgisi bulunamadı." });
        }
        catch
        {
            return BadRequest(new { message = "Geçerli formatta bir Excel dosyası yükleyin." });
        }

        return Ok(new { message = "Excel dosyası işlendi.", results });
    }

    [HttpGet("password-requests")]
    public async Task<IActionResult> PasswordRequests([FromQuery] bool includeCompleted = false)
    {
        return Ok(await BuildPasswordRequestQuery(includeCompleted).ToListAsync());
    }

    [HttpPost("password-requests/{id:int}/set-password")]
    public async Task<IActionResult> SetPassword(int id, ApiSetStudentPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Trim().Length < 6)
        {
            return BadRequest(new { message = "Yeni şifre en az 6 karakter olmalıdır." });
        }

        var passwordRequest = await _context.PasswordResetRequests
            .Include(item => item.Student)
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsCompleted);

        if (passwordRequest is null)
        {
            return NotFound(new { message = "Şifre talebi bulunamadı." });
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(passwordRequest.Student);
        var passwordResult = await _userManager.ResetPasswordAsync(passwordRequest.Student, token, request.NewPassword.Trim());
        if (!passwordResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "Şifre değiştirilemedi.",
                errors = passwordResult.Errors.Select(error => error.Description)
            });
        }

        passwordRequest.IsCompleted = true;
        passwordRequest.CompletedAt = DateTime.Now;
        passwordRequest.CompletedByTeacherId = _userManager.GetUserId(User);
        passwordRequest.Student.MustChangePassword = true;
        passwordRequest.Student.TemporaryPasswordIssuedAt = DateTime.Now;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Geçici şifre kaydedildi." });
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> Announcements()
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        return Ok(await _context.Announcements
            .Where(announcement => announcement.TeacherId == teacherId)
            .OrderByDescending(announcement => announcement.CreatedAt)
            .Select(announcement => new
            {
                id = announcement.Id,
                className = announcement.ClassName,
                message = announcement.Message,
                createdAt = announcement.CreatedAt,
                isActive = announcement.IsActive
            })
            .ToListAsync());
    }

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement(ApiAnnouncementRequest request)
    {
        if (!IsValidClass(request.Grade, request.Branch))
        {
            return BadRequest(new { message = "Geçerli sınıf ve şube seçin." });
        }

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { message = "Duyuru metni zorunludur." });
        }

        var announcement = new Announcement
        {
            TeacherId = _userManager.GetUserId(User) ?? string.Empty,
            ClassName = SchoolClassOptions.BuildClassName(request.Grade, request.Branch),
            Message = request.Message.Trim(),
            CreatedAt = DateTime.Now,
            IsActive = true
        };

        _context.Announcements.Add(announcement);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Duyuru yayinlandi.", id = announcement.Id });
    }

    [HttpDelete("announcements/{id:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var announcement = await _context.Announcements
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (announcement is null)
        {
            return NotFound(new { message = "Duyuru bulunamadı." });
        }

        _context.Announcements.Remove(announcement);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Duyuru silindi." });
    }

    private async Task<object?> BuildAssignmentDetailsAsync(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments
            .Include(item => item.Subject)
            .Include(item => item.Submissions)
            .ThenInclude(submission => submission.Student)
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (assignment is null)
        {
            return null;
        }

        var students = await _context.Users
            .Where(user => user.StudentNumber != null && user.ClassName == assignment.ClassName)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ToListAsync();

        var submissionsByStudentId = assignment.Submissions.ToDictionary(submission => submission.StudentId);
        var rows = students.Select(student =>
        {
            submissionsByStudentId.TryGetValue(student.Id, out var submission);
            return new
            {
                studentId = student.Id,
                studentFullName = student.FullName,
                studentNumber = student.StudentNumber ?? string.Empty,
                submissionId = submission?.Id,
                submittedAt = submission?.SubmittedAt,
                originalFileName = submission?.OriginalFileName,
                grade = submission?.Grade,
                teacherFeedback = submission?.TeacherFeedback
            };
        }).ToList();

        var (grade, branch) = SchoolClassOptions.SplitClassName(assignment.ClassName);
        return new
        {
            id = assignment.Id,
            title = assignment.Title,
            description = assignment.Description,
            subjectId = assignment.SubjectId,
            subjectName = assignment.Subject.Name,
            className = assignment.ClassName,
            grade,
            branch,
            dueDate = assignment.DueDate,
            assignmentOriginalFileName = assignment.AssignmentOriginalFileName,
            hasFile = assignment.AssignmentFilePath != null,
            rows
        };
    }

    private async Task<IActionResult?> ValidateAssignmentRequestAsync(ApiAssignmentSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { message = "Ödev başlığı zorunludur." });
        }

        if (!request.SubjectId.HasValue || !await TeacherCanUseSubjectAsync(request.SubjectId.Value))
        {
            return BadRequest(new { message = "Geçerli bir ders seçin." });
        }

        if (!IsValidClass(request.Grade, request.Branch))
        {
            return BadRequest(new { message = "Geçerli sınıf ve şube seçin." });
        }

        if (!request.DueDate.HasValue || request.DueDate.Value <= DateTime.Now)
        {
            return BadRequest(new { message = "Son teslim tarihi gelecekte olmalidir." });
        }

        return null;
    }

    private async Task<bool> TeacherCanUseSubjectAsync(int subjectId)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var teacherBranchSubjectId = await _context.Users
            .Where(user => user.Id == teacherId)
            .Select(user => user.BranchSubjectId)
            .FirstOrDefaultAsync();

        return !teacherBranchSubjectId.HasValue || teacherBranchSubjectId.Value == subjectId;
    }

    private IQueryable<object> BuildPasswordRequestQuery(bool includeCompleted)
    {
        return _context.PasswordResetRequests
            .Include(request => request.Student)
            .ThenInclude(student => student.Parent)
            .Where(request => request.Student.StudentNumber != null && (includeCompleted || !request.IsCompleted))
            .OrderBy(request => request.IsCompleted)
            .ThenBy(request => request.RequestedAt)
            .Select(request => new
            {
                id = request.Id,
                studentFullName = request.Student.FullName,
                studentNumber = request.Student.StudentNumber ?? string.Empty,
                className = request.Student.ClassName ?? string.Empty,
                parentFullName = request.Student.Parent != null ? request.Student.Parent.FullName : string.Empty,
                requestedAt = request.RequestedAt,
                isCompleted = request.IsCompleted,
                completedAt = request.CompletedAt
            } as object);
    }

    private async Task<ApiImportedStudentResult> CreateStudentWithParentAsync(
        int rowNumber,
        string firstName,
        string lastName,
        string studentNumber,
        string password,
        string parentName,
        string className)
    {
        var trimmedStudentNumber = studentNumber.Trim();
        var result = new ApiImportedStudentResult
        {
            RowNumber = rowNumber,
            StudentNumber = trimmedStudentNumber,
            StudentFullName = $"{firstName} {lastName}".Trim()
        };

        if (string.IsNullOrWhiteSpace(firstName)
            || string.IsNullOrWhiteSpace(lastName)
            || string.IsNullOrWhiteSpace(trimmedStudentNumber)
            || string.IsNullOrWhiteSpace(className))
        {
            result.Message = "Öğrenci adı, soyadı, numarası veya sınıf bilgisi eksik.";
            return result;
        }

        if (await _context.Users.AnyAsync(user => user.StudentNumber == trimmedStudentNumber || user.UserName == trimmedStudentNumber))
        {
            result.Message = "Bu öğrenci numarası zaten kayıtlı.";
            return result;
        }

        var cleanFirstName = firstName.Trim();
        var cleanLastName = lastName.Trim();
        var cleanParentName = string.IsNullOrWhiteSpace(parentName)
            ? $"Veli {cleanFirstName} {cleanLastName}".Trim()
            : parentName.Trim();
        var parentInfo = SplitFullName(cleanParentName);
        var parentUserName = $"veli-{trimmedStudentNumber}".ToLowerInvariant();
        var parentPassword = TemporaryPasswordGenerator.Create();
        var studentPassword = string.IsNullOrWhiteSpace(password) || password.Trim().Length < 6
            ? TemporaryPasswordGenerator.Create()
            : password.Trim();
        var parent = await _userManager.FindByNameAsync(parentUserName);
        var parentWasCreated = false;

        if (parent is null)
        {
            parent = new ApplicationUser
            {
                UserName = parentUserName,
                Email = $"{parentUserName}@veli.local",
                EmailConfirmed = true,
                FirstName = parentInfo.firstName,
                LastName = parentInfo.lastName,
                MustChangePassword = true,
                TemporaryPasswordIssuedAt = DateTime.Now
            };

            var parentCreateResult = await _userManager.CreateAsync(parent, parentPassword);
            if (!parentCreateResult.Succeeded)
            {
            result.Message = "Veli hesabı oluşturulamadı.";
                return result;
            }

            await _userManager.AddToRoleAsync(parent, AppRoles.Parent);
            parentWasCreated = true;
        }

        var student = new ApplicationUser
        {
            UserName = trimmedStudentNumber,
            Email = $"{trimmedStudentNumber}@ogrenci.local",
            EmailConfirmed = true,
            FirstName = cleanFirstName,
            LastName = cleanLastName,
            StudentNumber = trimmedStudentNumber,
            ClassName = className.Trim(),
            ParentId = parent.Id,
            MustChangePassword = true,
            TemporaryPasswordIssuedAt = DateTime.Now
        };

        var studentCreateResult = await _userManager.CreateAsync(student, studentPassword);
        if (!studentCreateResult.Succeeded)
        {
            result.Message = "Öğrenci oluşturulamadı. Numara benzersiz ve şifre en az 6 karakter olmalı.";
            return result;
        }

        await _userManager.AddToRoleAsync(student, AppRoles.Student);

        result.IsSuccess = true;
        result.ParentUserName = parentUserName;
        result.TemporaryStudentPassword = studentPassword;
        result.TemporaryParentPassword = parentWasCreated ? parentPassword : string.Empty;
        result.Message = parentWasCreated
            ? "Öğrenci ve veli hesabı oluşturuldu."
            : "Öğrenci mevcut veli hesabına bağlandı.";

        return result;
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

    private async Task CompletePasswordRequestsAsync(string studentId)
    {
        var teacherId = _userManager.GetUserId(User);
        var requests = await _context.PasswordResetRequests
            .Where(request => request.StudentId == studentId && !request.IsCompleted)
            .ToListAsync();

        foreach (var request in requests)
        {
            request.IsCompleted = true;
            request.CompletedAt = DateTime.Now;
            request.CompletedByTeacherId = teacherId;
        }

        if (requests.Any())
        {
            await _context.SaveChangesAsync();
        }
    }

    private static bool IsValidClass(string? grade, string? branch)
    {
        return SchoolClassOptions.IsValidGrade(grade) && SchoolClassOptions.IsValidBranch(branch);
    }

    private static string BuildClassName(ApiAssignmentSaveRequest request)
    {
        return SchoolClassOptions.BuildClassName(request.Grade, request.Branch);
    }

    private sealed record StudentImportLayout(
        int FirstDataRowNumber,
        int FirstNameColumn,
        int LastNameColumn,
        int StudentNumberColumn,
        int? GradeColumn,
        int? BranchColumn,
        int? FullNameColumn);

    private static StudentImportLayout BuildStudentImportLayout(IXLWorksheet worksheet)
    {
        var usedRange = worksheet.RangeUsed();
        if (usedRange is null)
        {
            throw new FormatException();
        }

        var firstUsedRowNumber = usedRange.FirstRow().RowNumber();
        var headerMap = BuildHeaderMap(worksheet.Row(firstUsedRowNumber));
        var hasFirstName = TryGetColumn(headerMap, out var firstNameColumn, "Ad", "İsim", "Isim", "Öğrenci Adı", "Ogrenci Adi", "Name", "First Name", "FirstName");
        var hasLastName = TryGetColumn(headerMap, out var lastNameColumn, "Soyad", "Öğrenci Soyadı", "Ogrenci Soyadi", "Surname", "Last Name", "LastName");
        var hasFullName = TryGetColumn(headerMap, out var fullNameColumn, "Ad Soyad", "Öğrenci", "Ogrenci", "Öğrenci Adı Soyadı", "Ogrenci Adi Soyadi", "Full Name", "FullName");
        var hasStudentNumber = TryGetColumn(headerMap, out var studentNumberColumn, "Öğrenci Numarası", "Ogrenci Numarasi", "Öğrenci No", "Ogrenci No", "Okul No", "Numara", "No", "Student Number", "StudentNumber");
        var hasGrade = TryGetColumn(headerMap, out var gradeColumn, "Sınıf", "Sinif", "Grade");
        var hasBranch = TryGetColumn(headerMap, out var branchColumn, "Şube", "Sube", "Branch");

        if (hasStudentNumber && ((hasFirstName && hasLastName) || hasFullName))
        {
            return new StudentImportLayout(
                FirstDataRowNumber: firstUsedRowNumber + 1,
                FirstNameColumn: hasFirstName ? firstNameColumn : fullNameColumn,
                LastNameColumn: hasLastName ? lastNameColumn : fullNameColumn,
                StudentNumberColumn: studentNumberColumn,
                GradeColumn: hasGrade ? gradeColumn : null,
                BranchColumn: hasBranch ? branchColumn : null,
                FullNameColumn: hasFullName ? fullNameColumn : null);
        }

        return new StudentImportLayout(
            FirstDataRowNumber: firstUsedRowNumber,
            FirstNameColumn: 1,
            LastNameColumn: 2,
            StudentNumberColumn: 3,
            GradeColumn: null,
            BranchColumn: null,
            FullNameColumn: null);
    }

    private static Dictionary<string, int> BuildHeaderMap(IXLRow headerRow)
    {
        return headerRow.CellsUsed()
            .Select(cell => new
            {
                Key = NormalizeHeader(cell.GetString()),
                ColumnNumber = cell.Address.ColumnNumber
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Key))
            .GroupBy(item => item.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().ColumnNumber, StringComparer.Ordinal);
    }

    private static bool TryGetColumn(Dictionary<string, int> headerMap, out int columnNumber, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (headerMap.TryGetValue(NormalizeHeader(alias), out var foundColumnNumber))
            {
                columnNumber = foundColumnNumber;
                return true;
            }
        }

        columnNumber = 0;
        return false;
    }

    private static string GetCellValue(IXLRow row, int columnNumber)
    {
        return row.Cell(columnNumber).GetFormattedString().Trim();
    }

    private static string GetOptionalCellValue(IXLRow row, int? columnNumber)
    {
        return columnNumber.HasValue ? GetCellValue(row, columnNumber.Value) : string.Empty;
    }

    private static string NormalizeStudentNumber(string value)
    {
        var normalized = value.Trim();
        if ((normalized.EndsWith(".0", StringComparison.Ordinal) || normalized.EndsWith(",0", StringComparison.Ordinal))
            && normalized.Count(character => character is '.' or ',') == 1)
        {
            normalized = normalized[..^2];
        }

        return new string(normalized.Where(character => !char.IsWhiteSpace(character)).ToArray());
    }

    private static bool IsStudentImportRowEmpty(params string[] values)
    {
        return values.All(string.IsNullOrWhiteSpace);
    }

    private static string NormalizeHeader(string value)
    {
        var normalizedValue = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalizedValue.Length);

        foreach (var character in normalizedValue)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(character);
            if (unicodeCategory == UnicodeCategory.NonSpacingMark || !char.IsLetterOrDigit(character))
            {
                continue;
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    private static (string firstName, string lastName) SplitFullName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return ("Veli", string.Empty);
        }

        if (parts.Length == 1)
        {
            return (parts[0], string.Empty);
        }

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }

    private static bool TryParseGrade(string grade, out decimal parsedGrade)
    {
        return decimal.TryParse(grade, NumberStyles.Number, CultureInfo.InvariantCulture, out parsedGrade)
            || decimal.TryParse(grade, NumberStyles.Number, new CultureInfo("tr-TR"), out parsedGrade);
    }
}

public sealed class ApiAssignmentSaveRequest
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? SubjectId { get; set; }

    public string Grade { get; set; } = string.Empty;

    public string Branch { get; set; } = string.Empty;

    public DateTime? DueDate { get; set; }

    public IFormFile? AssignmentFile { get; set; }
}

public sealed class ApiImportStudentsRequest
{
    public string Grade { get; set; } = string.Empty;

    public string Branch { get; set; } = string.Empty;

    public IFormFile? ExcelFile { get; set; }
}

public record ApiGradeSubmissionRequest(string Grade, string? TeacherFeedback);

public record ApiCreateStudentRequest(
    string FirstName,
    string LastName,
    string StudentNumber,
    string Grade,
    string Branch,
    string? Password,
    string? ParentName);

public record ApiSetStudentPasswordRequest(string NewPassword);

public record ApiAnnouncementRequest(string Grade, string Branch, string Message);

public sealed class ApiImportedStudentResult
{
    public int RowNumber { get; set; }

    public string StudentNumber { get; set; } = string.Empty;

    public string StudentFullName { get; set; } = string.Empty;

    public bool IsSuccess { get; set; }

    public string Message { get; set; } = string.Empty;

    public string ParentUserName { get; set; } = string.Empty;

    public string TemporaryStudentPassword { get; set; } = string.Empty;

    public string TemporaryParentPassword { get; set; } = string.Empty;
}
