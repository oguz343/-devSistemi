using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Authorization;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;
using SchoolHomeworkTracking.ViewModels.Teacher;

namespace SchoolHomeworkTracking.Controllers;

[Authorize(Roles = AppRoles.Teacher)]
public class TeacherController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeacherController(
        ApplicationDbContext context,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignmentQuery = _context.Assignments.Where(assignment => assignment.TeacherId == teacherId);

        var model = new TeacherDashboardViewModel
        {
            AssignmentCount = await assignmentQuery.CountAsync(),
            StudentCount = await _context.Users.CountAsync(user => user.StudentNumber != null),
            SubmissionCount = await _context.Submissions.CountAsync(submission => submission.Assignment.TeacherId == teacherId),
            UngradedSubmissionCount = await _context.Submissions.CountAsync(submission =>
                submission.Assignment.TeacherId == teacherId && submission.Grade == null),
            RecentAssignments = await assignmentQuery
                .Include(assignment => assignment.Subject)
                .Include(assignment => assignment.Submissions)
                .OrderByDescending(assignment => assignment.CreatedAt)
                .Take(5)
                .Select(assignment => new TeacherAssignmentSummaryViewModel
                {
                    Id = assignment.Id,
                    Title = assignment.Title,
                    SubjectName = assignment.Subject.Name,
                    ClassName = assignment.ClassName,
                    DueDate = assignment.DueDate,
                    SubmissionCount = assignment.Submissions.Count
                })
                .ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> Assignments()
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignments = await _context.Assignments
            .Where(assignment => assignment.TeacherId == teacherId)
            .Include(assignment => assignment.Subject)
            .Include(assignment => assignment.Submissions)
            .OrderByDescending(assignment => assignment.CreatedAt)
            .Select(assignment => new TeacherAssignmentSummaryViewModel
            {
                Id = assignment.Id,
                Title = assignment.Title,
                SubjectName = assignment.Subject.Name,
                ClassName = assignment.ClassName,
                DueDate = assignment.DueDate,
                SubmissionCount = assignment.Submissions.Count
            })
            .ToListAsync();

        return View(assignments);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new CreateAssignmentViewModel
        {
            DueDate = DateTime.Now.AddDays(7),
            Subjects = await GetSubjectSelectListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssignmentViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync();

        if (model.DueDate <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.DueDate), "Son teslim tarihi gelecekte olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        StoredFile? storedFile = null;
        try
        {
            if (model.AssignmentFile is not null)
            {
                storedFile = await _fileStorageService.SaveAssignmentFileAsync(model.AssignmentFile);
            }
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(nameof(model.AssignmentFile), exception.Message);
            return View(model);
        }

        var assignment = new Assignment
        {
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            SubjectId = model.SubjectId!.Value,
            ClassName = model.ClassName.Trim(),
            DueDate = model.DueDate,
            AssignmentFilePath = storedFile?.RelativePath,
            AssignmentOriginalFileName = storedFile?.OriginalFileName,
            TeacherId = _userManager.GetUserId(User) ?? string.Empty,
            CreatedAt = DateTime.Now
        };

        _context.Assignments.Add(assignment);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Ödev başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Assignments));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments.FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);
        if (assignment is null)
        {
            return NotFound();
        }

        return View(new EditAssignmentViewModel
        {
            Id = assignment.Id,
            Title = assignment.Title,
            Description = assignment.Description,
            SubjectId = assignment.SubjectId,
            ClassName = assignment.ClassName,
            DueDate = assignment.DueDate,
            CurrentFilePath = assignment.AssignmentFilePath,
            CurrentOriginalFileName = assignment.AssignmentOriginalFileName,
            Subjects = await GetSubjectSelectListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditAssignmentViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync();

        if (model.DueDate <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.DueDate), "Son teslim tarihi gelecekte olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments.FirstOrDefaultAsync(item => item.Id == model.Id && item.TeacherId == teacherId);
        if (assignment is null)
        {
            return NotFound();
        }

        StoredFile? storedFile = null;
        try
        {
            if (model.AssignmentFile is not null)
            {
                storedFile = await _fileStorageService.SaveAssignmentFileAsync(model.AssignmentFile);
            }
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(nameof(model.AssignmentFile), exception.Message);
            model.CurrentFilePath = assignment.AssignmentFilePath;
            model.CurrentOriginalFileName = assignment.AssignmentOriginalFileName;
            return View(model);
        }

        if (storedFile is not null)
        {
            _fileStorageService.DeleteIfExists(assignment.AssignmentFilePath);
            assignment.AssignmentFilePath = storedFile.RelativePath;
            assignment.AssignmentOriginalFileName = storedFile.OriginalFileName;
        }

        assignment.Title = model.Title.Trim();
        assignment.Description = model.Description?.Trim();
        assignment.SubjectId = model.SubjectId!.Value;
        assignment.ClassName = model.ClassName.Trim();
        assignment.DueDate = model.DueDate;
        assignment.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Ödev başarıyla güncellendi.";

        return RedirectToAction(nameof(Details), new { id = assignment.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments
            .Include(item => item.Submissions)
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (assignment is null)
        {
            return NotFound();
        }

        _fileStorageService.DeleteIfExists(assignment.AssignmentFilePath);
        foreach (var submission in assignment.Submissions)
        {
            _fileStorageService.DeleteIfExists(submission.FilePath);
        }

        _context.Assignments.Remove(assignment);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Ödev silindi.";

        return RedirectToAction(nameof(Assignments));
    }

    public async Task<IActionResult> Details(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments
            .Include(item => item.Subject)
            .Include(item => item.Submissions)
            .ThenInclude(submission => submission.Student)
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (assignment is null)
        {
            return NotFound();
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
            return new StudentSubmissionRowViewModel
            {
                StudentFullName = student.FullName,
                StudentNumber = student.StudentNumber ?? string.Empty,
                SubmissionId = submission?.Id,
                SubmittedAt = submission?.SubmittedAt,
                OriginalFileName = submission?.OriginalFileName,
                Grade = submission?.Grade,
                TeacherFeedback = submission?.TeacherFeedback
            };
        }).ToList();

        var model = new TeacherAssignmentDetailsViewModel
        {
            Id = assignment.Id,
            Title = assignment.Title,
            Description = assignment.Description,
            SubjectName = assignment.Subject.Name,
            ClassName = assignment.ClassName,
            DueDate = assignment.DueDate,
            AssignmentFilePath = assignment.AssignmentFilePath,
            AssignmentOriginalFileName = assignment.AssignmentOriginalFileName,
            Rows = rows
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GradeSubmission(int submissionId, int assignmentId, string grade, string? teacherFeedback)
    {
        if (!TryParseGrade(grade, out var parsedGrade) || parsedGrade < 0 || parsedGrade > 100)
        {
            TempData["Error"] = "Not 0 ile 100 arasında olmalıdır.";
            return RedirectToAction(nameof(Details), new { id = assignmentId });
        }

        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var submission = await _context.Submissions
            .Include(item => item.Assignment)
            .FirstOrDefaultAsync(item => item.Id == submissionId && item.Assignment.TeacherId == teacherId);

        if (submission is null)
        {
            return NotFound();
        }

        submission.Grade = Math.Round(parsedGrade, 2);
        submission.TeacherFeedback = teacherFeedback?.Trim();
        await _context.SaveChangesAsync();

        TempData["Success"] = "Not başarıyla kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = submission.AssignmentId });
    }

    [HttpGet]
    public IActionResult ImportStudents()
    {
        return View(new ImportStudentsViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> ImportStudents(ImportStudentsViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await using var stream = model.ExcelFile!.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();

            if (worksheet is null || worksheet.Row(1).IsEmpty())
            {
                throw new FormatException();
            }

            var headerMap = BuildHeaderMap(worksheet.Row(1));
            var nameColumn = GetRequiredColumn(headerMap, "Ad", "İsim", "Name", "First Name", "FirstName");
            var surnameColumn = GetRequiredColumn(headerMap, "Soyad", "Soyadı", "Surname", "Last Name", "LastName");
            var studentNumberColumn = GetRequiredColumn(headerMap, "Öğrenci Numarası", "Öğrenci No", "Numara", "Student Number", "StudentNumber");
            var passwordColumn = GetRequiredColumn(headerMap, "Şifre", "Parola", "Password");
            var parentNameColumn = GetRequiredColumn(headerMap, "Veli Adı", "Veli Adı Soyadı", "Veli", "Parent Name", "ParentName");

            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                var firstName = GetCellValue(row, nameColumn);
                var lastName = GetCellValue(row, surnameColumn);
                var studentNumber = GetCellValue(row, studentNumberColumn);
                var password = GetCellValue(row, passwordColumn);
                var parentName = GetCellValue(row, parentNameColumn);

                if (IsStudentImportRowEmpty(firstName, lastName, studentNumber, password, parentName))
                {
                    continue;
                }

                var result = await ImportStudentRowAsync(
                    row.RowNumber(),
                    firstName,
                    lastName,
                    studentNumber,
                    password,
                    parentName,
                    model.ClassName.Trim());

                model.Results.Add(result);
            }

            TempData["Success"] = "Excel dosyası işlendi.";
        }
        catch (FormatException)
        {
            ModelState.AddModelError(nameof(model.ExcelFile), "Excel başlıklarını kontrol edin. Beklenen başlıklar: Ad, Soyad, Öğrenci Numarası, Şifre, Veli Adı.");
        }
        catch
        {
            ModelState.AddModelError(nameof(model.ExcelFile), "Lütfen geçerli formatta bir Excel dosyası yükleyin.");
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult CreateStudent()
    {
        return View(new CreateStudentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudent(CreateStudentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await CreateStudentWithParentAsync(
            0,
            model.FirstName,
            model.LastName,
            model.StudentNumber,
            model.Password,
            model.ParentName,
            model.ClassName);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["Success"] = string.IsNullOrWhiteSpace(result.TemporaryParentPassword)
            ? $"Öğrenci eklendi. Veli kullanıcı adı: {result.ParentUserName}."
            : $"Öğrenci eklendi. Veli kullanıcı adı: {result.ParentUserName}, geçici veli şifresi: {result.TemporaryParentPassword}.";

        return RedirectToAction(nameof(Students));
    }

    public async Task<IActionResult> Students()
    {
        var students = await _context.Users
            .Include(user => user.Parent)
            .Where(user => user.StudentNumber != null)
            .OrderBy(user => user.ClassName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new TeacherStudentListItemViewModel
            {
                StudentNumber = user.StudentNumber ?? string.Empty,
                FullName = user.FullName,
                ClassName = user.ClassName ?? string.Empty,
                ParentFullName = user.Parent != null ? user.Parent.FullName : string.Empty,
                ParentUserName = user.Parent != null ? user.Parent.UserName ?? string.Empty : string.Empty
            })
            .ToListAsync();

        return View(students);
    }

    private async Task<ImportedStudentResultViewModel> ImportStudentRowAsync(
        int rowNumber,
        string firstName,
        string lastName,
        string studentNumber,
        string password,
        string parentName,
        string className)
    {
        return await CreateStudentWithParentAsync(rowNumber, firstName, lastName, studentNumber, password, parentName, className);
    }

    private async Task<ImportedStudentResultViewModel> CreateStudentWithParentAsync(
        int rowNumber,
        string firstName,
        string lastName,
        string studentNumber,
        string password,
        string parentName,
        string className)
    {
        var trimmedStudentNumber = studentNumber.Trim();
        var result = new ImportedStudentResultViewModel
        {
            RowNumber = rowNumber,
            StudentNumber = trimmedStudentNumber,
            StudentFullName = $"{firstName} {lastName}".Trim()
        };

        if (string.IsNullOrWhiteSpace(firstName)
            || string.IsNullOrWhiteSpace(lastName)
            || string.IsNullOrWhiteSpace(trimmedStudentNumber)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(parentName)
            || string.IsNullOrWhiteSpace(className))
        {
            result.Message = "Zorunlu alanlardan biri eksik.";
            return result;
        }

        if (await _context.Users.AnyAsync(user => user.StudentNumber == trimmedStudentNumber || user.UserName == trimmedStudentNumber))
        {
            result.Message = "Bu öğrenci numarası zaten kayıtlı.";
            return result;
        }

        var parentInfo = SplitFullName(parentName);
        var parentUserName = $"veli-{trimmedStudentNumber}".ToLowerInvariant();
        var parentPassword = CreateParentPassword(trimmedStudentNumber);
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
                LastName = parentInfo.lastName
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
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            StudentNumber = trimmedStudentNumber,
            ClassName = className.Trim(),
            ParentId = parent.Id
        };

        var studentCreateResult = await _userManager.CreateAsync(student, password.Trim());
        if (!studentCreateResult.Succeeded)
        {
            result.Message = "Öğrenci oluşturulamadı. Öğrenci numarasının benzersiz ve şifrenin en az 6 karakter olduğundan emin olun.";
            return result;
        }

        await _userManager.AddToRoleAsync(student, AppRoles.Student);

        result.IsSuccess = true;
        result.ParentUserName = parentUserName;
        result.TemporaryParentPassword = parentWasCreated ? parentPassword : string.Empty;
        result.Message = parentWasCreated
            ? "Öğrenci ve veli hesabı oluşturuldu."
            : "Öğrenci oluşturuldu ve mevcut veli hesabına bağlandı.";

        return result;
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

    private static int GetRequiredColumn(Dictionary<string, int> headerMap, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (headerMap.TryGetValue(NormalizeHeader(alias), out var columnNumber))
            {
                return columnNumber;
            }
        }

        throw new FormatException();
    }

    private static string GetCellValue(IXLRow row, int columnNumber)
    {
        return row.Cell(columnNumber).GetFormattedString().Trim();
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
            if (unicodeCategory == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (!char.IsLetterOrDigit(character))
            {
                continue;
            }

            var lowerCharacter = char.ToLowerInvariant(character);
            builder.Append(lowerCharacter switch
            {
                'ı' => 'i',
                'ğ' => 'g',
                'ü' => 'u',
                'ş' => 's',
                'ö' => 'o',
                'ç' => 'c',
                _ => lowerCharacter
            });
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

    private static string CreateParentPassword(string studentNumber)
    {
        var safeStudentNumber = new string(studentNumber.Where(char.IsLetterOrDigit).ToArray());
        return $"Veli{safeStudentNumber}!";
    }

    private static bool TryParseGrade(string grade, out decimal parsedGrade)
    {
        return decimal.TryParse(grade, NumberStyles.Number, CultureInfo.InvariantCulture, out parsedGrade)
            || decimal.TryParse(grade, NumberStyles.Number, new CultureInfo("tr-TR"), out parsedGrade);
    }
}
