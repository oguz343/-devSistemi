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
using SchoolHomeworkTracking.ViewModels.Shared;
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
            PendingPasswordRequestCount = await _context.PasswordResetRequests.CountAsync(request => !request.IsCompleted),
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
                .ToListAsync(),
            RecentPasswordRequests = await BuildPasswordRequestQuery(includeCompleted: false)
                .Take(5)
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
        var model = new CreateAssignmentViewModel
        {
            DueDate = DateTime.Now.AddDays(7),
            Subjects = await GetSubjectSelectListAsync()
        };
        PrepareClassOptions(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssignmentViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync(model.SubjectId);
        PrepareClassOptions(model);
        ValidateClassSelection(model);

        if (model.SubjectId.HasValue && !await TeacherCanUseSubjectAsync(model.SubjectId.Value))
        {
            ModelState.AddModelError(nameof(model.SubjectId), "Yalnızca atanmış branş dersiniz için ödev oluşturabilirsiniz.");
        }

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
            ClassName = BuildClassName(model),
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

        var (grade, branch) = SchoolClassOptions.SplitClassName(assignment.ClassName);
        var model = new EditAssignmentViewModel
        {
            Id = assignment.Id,
            Title = assignment.Title,
            Description = assignment.Description,
            SubjectId = assignment.SubjectId,
            Grade = grade,
            Branch = branch,
            DueDate = assignment.DueDate,
            CurrentFilePath = assignment.AssignmentFilePath,
            CurrentOriginalFileName = assignment.AssignmentOriginalFileName,
            Subjects = await GetSubjectSelectListAsync(assignment.SubjectId)
        };
        PrepareClassOptions(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditAssignmentViewModel model)
    {
        model.Subjects = await GetSubjectSelectListAsync(model.SubjectId);
        PrepareClassOptions(model);
        ValidateClassSelection(model);

        if (model.SubjectId.HasValue && !await TeacherCanUseSubjectAsync(model.SubjectId.Value))
        {
            ModelState.AddModelError(nameof(model.SubjectId), "Yalnızca atanmış branş dersiniz için ödev oluşturabilirsiniz.");
        }

        if (model.DueDate <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.DueDate), "Son teslim tarihi gelecekte olmalıdır.");
        }

        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var assignment = await _context.Assignments.FirstOrDefaultAsync(item => item.Id == model.Id && item.TeacherId == teacherId);
        if (assignment is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.CurrentFilePath = assignment.AssignmentFilePath;
            model.CurrentOriginalFileName = assignment.AssignmentOriginalFileName;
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
        assignment.ClassName = BuildClassName(model);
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
        var model = new ImportStudentsViewModel();
        PrepareClassOptions(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> ImportStudents(ImportStudentsViewModel model)
    {
        PrepareClassOptions(model);
        ValidateClassSelection(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await using var stream = model.ExcelFile!.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();

            if (worksheet is null || worksheet.RangeUsed() is null)
            {
                throw new FormatException();
            }

            var layout = BuildStudentImportLayout(worksheet);
            var defaultClassName = BuildClassName(model); // Formdan seçilen varsayılan sınıf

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
                
                // Şifre ve Veli Adı için sabit boşluk gönderiyoruz, sistem bunları kendisi oluşturacak.
                var password = string.Empty;
                var parentName = string.Empty;
                
                // Sınıf ve Şube sütunlarını okuyoruz
                var excelGrade = GetOptionalCellValue(row, layout.GradeColumn);
                var excelBranch = GetOptionalCellValue(row, layout.BranchColumn);
                
                var rowClassName = defaultClassName;

                // Excel'de sınıf ve şube belirtilmişse, o veriyi kullanıyoruz. Aksi halde formdaki veriyi.
                if (!string.IsNullOrWhiteSpace(excelGrade) && !string.IsNullOrWhiteSpace(excelBranch))
                {
                    rowClassName = SchoolClassOptions.BuildClassName(excelGrade.Trim(), excelBranch.Trim());
                }

                if (IsStudentImportRowEmpty(firstName, lastName, studentNumber))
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
                    rowClassName);

                model.Results.Add(result);
            }

            TempData["Success"] = "Excel dosyası işlendi.";
        }
        catch (FormatException)
        {
            ModelState.AddModelError(nameof(model.ExcelFile), "Excel dosyasında öğrenci bilgisi bulunamadı. Başlık varsa Ad, Soyad, Öğrenci No, Sınıfı, Şubesi benzeri adlar kullanılabilir; başlık yoksa ilk 3 sütun sırayla okunur.");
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
        var model = new CreateStudentViewModel();
        PrepareClassOptions(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudent(CreateStudentViewModel model)
    {
        PrepareClassOptions(model);
        ValidateClassSelection(model);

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
            BuildClassName(model));

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["Success"] = string.IsNullOrWhiteSpace(result.TemporaryParentPassword)
            ? $"Öğrenci eklendi. Öğrenci geçici şifresi: {result.TemporaryStudentPassword}. Veli kullanıcı adı: {result.ParentUserName}."
            : $"Öğrenci eklendi. Öğrenci geçici şifresi: {result.TemporaryStudentPassword}. Veli kullanıcı adı: {result.ParentUserName}, geçici veli şifresi: {result.TemporaryParentPassword}.";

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

    public async Task<IActionResult> PasswordRequests()
    {
        var requests = await BuildPasswordRequestQuery(includeCompleted: true).ToListAsync();
        return View(requests);
    }

    [HttpGet]
    public async Task<IActionResult> SetPassword(int id)
    {
        var model = await BuildSetPasswordModelAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPassword(SetStudentPasswordViewModel model)
    {
        var request = await _context.PasswordResetRequests
            .Include(item => item.Student)
            .FirstOrDefaultAsync(item => item.Id == model.RequestId && !item.IsCompleted);

        if (request is null)
        {
            return NotFound();
        }

        model.StudentFullName = request.Student.FullName;
        model.StudentNumber = request.Student.StudentNumber ?? string.Empty;
        model.ClassName = request.Student.ClassName ?? string.Empty;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(request.Student);
        var passwordResult = await _userManager.ResetPasswordAsync(request.Student, token, model.NewPassword);
        if (!passwordResult.Succeeded)
        {
            foreach (var error in passwordResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        request.IsCompleted = true;
        request.CompletedAt = DateTime.Now;
        request.CompletedByTeacherId = _userManager.GetUserId(User);
        request.Student.MustChangePassword = true;
        request.Student.TemporaryPasswordIssuedAt = DateTime.Now;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Öğrenciye tek kullanımlık geçici şifre verildi. Öğrenci ilk girişte kendi yeni şifresini oluşturacak.";
        return RedirectToAction(nameof(PasswordRequests));
    }

    [HttpGet]
    public async Task<IActionResult> Announcements()
    {
        return View(await BuildAnnouncementsPageAsync(new AnnouncementFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAnnouncement(TeacherAnnouncementsViewModel model)
    {
        PrepareClassOptions(model.Form);
        ValidateClassSelection(model.Form, "Form.");

        if (!ModelState.IsValid)
        {
            return View("Announcements", await BuildAnnouncementsPageAsync(model.Form));
        }

        _context.Announcements.Add(new Announcement
        {
            TeacherId = _userManager.GetUserId(User) ?? string.Empty,
            ClassName = BuildClassName(model.Form),
            Message = model.Form.Message.Trim(),
            CreatedAt = DateTime.Now,
            IsActive = true
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Duyuru yayınlandı.";
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var announcement = await _context.Announcements
            .FirstOrDefaultAsync(item => item.Id == id && item.TeacherId == teacherId);

        if (announcement is null)
        {
            return NotFound();
        }

        _context.Announcements.Remove(announcement);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Duyuru silindi.";
        return RedirectToAction(nameof(Announcements));
    }

    private async Task<TeacherAnnouncementsViewModel> BuildAnnouncementsPageAsync(AnnouncementFormViewModel form)
    {
        PrepareClassOptions(form);
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;

        return new TeacherAnnouncementsViewModel
        {
            Form = form,
            Announcements = await _context.Announcements
                .Where(announcement => announcement.TeacherId == teacherId)
                .OrderByDescending(announcement => announcement.CreatedAt)
                .Select(announcement => new AnnouncementListItemViewModel
                {
                    Id = announcement.Id,
                    ClassName = announcement.ClassName,
                    Message = announcement.Message,
                    CreatedAt = announcement.CreatedAt,
                    IsActive = announcement.IsActive
                })
                .ToListAsync()
        };
    }

    private IQueryable<PasswordResetRequestListItemViewModel> BuildPasswordRequestQuery(bool includeCompleted)
    {
        return _context.PasswordResetRequests
            .Include(request => request.Student)
            .ThenInclude(student => student.Parent)
            .Where(request => request.Student.StudentNumber != null && (includeCompleted || !request.IsCompleted))
            .OrderBy(request => request.IsCompleted)
            .ThenBy(request => request.RequestedAt)
            .Select(request => new PasswordResetRequestListItemViewModel
            {
                Id = request.Id,
                StudentFullName = request.Student.FullName,
                StudentNumber = request.Student.StudentNumber ?? string.Empty,
                ClassName = request.Student.ClassName ?? string.Empty,
                ParentFullName = request.Student.Parent != null ? request.Student.Parent.FullName : string.Empty,
                RequestedAt = request.RequestedAt,
                IsCompleted = request.IsCompleted,
                CompletedAt = request.CompletedAt
            });
    }

    private async Task<SetStudentPasswordViewModel?> BuildSetPasswordModelAsync(int requestId)
    {
        return await _context.PasswordResetRequests
            .Include(request => request.Student)
            .Where(request => request.Id == requestId && !request.IsCompleted)
            .Select(request => new SetStudentPasswordViewModel
            {
                RequestId = request.Id,
                StudentFullName = request.Student.FullName,
                StudentNumber = request.Student.StudentNumber ?? string.Empty,
                ClassName = request.Student.ClassName ?? string.Empty
            })
            .FirstOrDefaultAsync();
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
            result.Message = "Öğrenci oluşturulamadı. Öğrenci numarasının benzersiz ve şifrenin en az 6 karakter olduğundan emin olun.";
            return result;
        }

        await _userManager.AddToRoleAsync(student, AppRoles.Student);

        result.IsSuccess = true;
        result.ParentUserName = parentUserName;
        result.TemporaryStudentPassword = studentPassword;
        result.TemporaryParentPassword = parentWasCreated ? parentPassword : string.Empty;
        result.Message = parentWasCreated
            ? "Öğrenci ve veli hesabı oluşturuldu. İlk girişte ikisi de kendi şifresini belirleyecek."
            : "Öğrenci oluşturuldu ve mevcut veli hesabına bağlandı. Öğrenci ilk girişte kendi şifresini belirleyecek.";

        return result;
    }

    private async Task<IEnumerable<SelectListItem>> GetSubjectSelectListAsync(int? includeSubjectId = null)
    {
        var teacherId = _userManager.GetUserId(User) ?? string.Empty;
        var teacherBranchSubjectId = await _context.Users
            .Where(user => user.Id == teacherId)
            .Select(user => user.BranchSubjectId)
            .FirstOrDefaultAsync();

        var query = _context.Subjects.AsQueryable();
        if (teacherBranchSubjectId.HasValue)
        {
            query = query.Where(subject =>
                subject.Id == teacherBranchSubjectId.Value
                || (includeSubjectId.HasValue && subject.Id == includeSubjectId.Value));
        }

        return await query
            .OrderBy(subject => subject.Name)
            .Select(subject => new SelectListItem
            {
                Value = subject.Id.ToString(CultureInfo.InvariantCulture),
                Text = subject.Name
            })
            .ToListAsync();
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

    private static void PrepareClassOptions(IClassSelectionViewModel model)
    {
        model.GradeOptions = SchoolClassOptions.Grades.Select(grade => new SelectListItem
        {
            Value = grade,
            Text = $"{grade}. Sınıf",
            Selected = grade == model.Grade
        }).ToList();

        model.BranchOptions = SchoolClassOptions.Branches.Select(branch => new SelectListItem
        {
            Value = branch,
            Text = branch,
            Selected = branch == model.Branch
        }).ToList();
    }

    private void ValidateClassSelection(IClassSelectionViewModel model, string prefix = "")
    {
        if (!string.IsNullOrWhiteSpace(model.Grade) && !SchoolClassOptions.IsValidGrade(model.Grade))
        {
            ModelState.AddModelError($"{prefix}{nameof(model.Grade)}", "Geçerli bir sınıf seviyesi seçin.");
        }

        if (!string.IsNullOrWhiteSpace(model.Branch) && !SchoolClassOptions.IsValidBranch(model.Branch))
        {
            ModelState.AddModelError($"{prefix}{nameof(model.Branch)}", "Geçerli bir şube seçin.");
        }
    }

    private static string BuildClassName(IClassSelectionViewModel model)
    {
        return SchoolClassOptions.BuildClassName(model.Grade, model.Branch);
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
        var hasFirstName = TryGetColumn(headerMap, out var firstNameColumn, "Ad", "İsim", "Ogrenci Adi", "Öğrenci Adı", "Name", "First Name", "FirstName");
        var hasLastName = TryGetColumn(headerMap, out var lastNameColumn, "Soyad", "Soyadı", "Ogrenci Soyadi", "Öğrenci Soyadı", "Surname", "Last Name", "LastName");
        var hasFullName = TryGetColumn(headerMap, out var fullNameColumn, "Ad Soyad", "Adı Soyadı", "Öğrenci", "Öğrenci Adı Soyadı", "Full Name", "FullName");
        var hasStudentNumber = TryGetColumn(headerMap, out var studentNumberColumn, "Öğrenci Numarası", "Öğrenci No", "Okul No", "Numara", "No", "Student Number", "StudentNumber");
        
        var hasGrade = TryGetColumn(headerMap, out var gradeColumn, "Sınıf", "Sınıfı", "Sinif", "Grade");
        var hasBranch = TryGetColumn(headerMap, out var branchColumn, "Şube", "Şubesi", "Sube", "Branch");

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