using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using SchoolHomeworkTracking.Data;
using SchoolHomeworkTracking.Models;
using SchoolHomeworkTracking.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=school_homework.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = false;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "SchoolHomeworkTracking.Auth";
    options.Cookie.HttpOnly = true;
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, fieldName) =>
        $"{fieldName} alanı için girilen değer geçerli değil.");
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(fieldName =>
        $"{fieldName} alanı zorunludur.");
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() =>
        "Zorunlu değer eksik.");
    options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(fieldName =>
        $"{fieldName} alanı için girilen değer geçerli değil.");
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(value =>
        "Girilen değer geçerli değil.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(fieldName =>
        $"{fieldName} alanı sayı olmalıdır.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(fieldName =>
        $"{fieldName} alanı boş bırakılamaz.");
});
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

var app = builder.Build();

var turkishCulture = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkishCulture),
    SupportedCultures = new[] { turkishCulture },
    SupportedUICultures = new[] { turkishCulture }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

await DatabaseSeeder.SeedAsync(app.Services, app.Configuration);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
