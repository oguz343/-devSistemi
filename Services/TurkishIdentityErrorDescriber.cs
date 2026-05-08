using Microsoft.AspNetCore.Identity;

namespace SchoolHomeworkTracking.Services;

public sealed class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError()
    {
        return Error(nameof(DefaultError), "İşlem tamamlanamadı.");
    }

    public override IdentityError ConcurrencyFailure()
    {
        return Error(nameof(ConcurrencyFailure), "Kayıt başka bir işlem tarafından değiştirildi. Lütfen tekrar deneyin.");
    }

    public override IdentityError PasswordMismatch()
    {
        return Error(nameof(PasswordMismatch), "Mevcut şifre hatalı.");
    }

    public override IdentityError InvalidToken()
    {
        return Error(nameof(InvalidToken), "Şifre sıfırlama anahtarı geçersiz.");
    }

    public override IdentityError LoginAlreadyAssociated()
    {
        return Error(nameof(LoginAlreadyAssociated), "Bu giriş bilgisi başka bir hesapla eşleştirilmiş.");
    }

    public override IdentityError InvalidUserName(string? userName)
    {
        return Error(nameof(InvalidUserName), $"'{userName}' geçerli bir kullanıcı adı değildir.");
    }

    public override IdentityError InvalidEmail(string? email)
    {
        return Error(nameof(InvalidEmail), $"'{email}' geçerli bir e-posta adresi değildir.");
    }

    public override IdentityError DuplicateUserName(string userName)
    {
        return Error(nameof(DuplicateUserName), $"'{userName}' kullanıcı adı zaten kullanılıyor.");
    }

    public override IdentityError DuplicateEmail(string email)
    {
        return Error(nameof(DuplicateEmail), $"'{email}' e-posta adresi zaten kullanılıyor.");
    }

    public override IdentityError InvalidRoleName(string? role)
    {
        return Error(nameof(InvalidRoleName), $"'{role}' geçerli bir rol değildir.");
    }

    public override IdentityError DuplicateRoleName(string role)
    {
        return Error(nameof(DuplicateRoleName), $"'{role}' rolü zaten kayıtlı.");
    }

    public override IdentityError UserAlreadyHasPassword()
    {
        return Error(nameof(UserAlreadyHasPassword), "Kullanıcının zaten şifresi var.");
    }

    public override IdentityError UserLockoutNotEnabled()
    {
        return Error(nameof(UserLockoutNotEnabled), "Bu kullanıcı için kilitleme etkin değil.");
    }

    public override IdentityError UserAlreadyInRole(string role)
    {
        return Error(nameof(UserAlreadyInRole), $"Kullanıcı zaten '{role}' rolünde.");
    }

    public override IdentityError UserNotInRole(string role)
    {
        return Error(nameof(UserNotInRole), $"Kullanıcı '{role}' rolünde değil.");
    }

    public override IdentityError PasswordTooShort(int length)
    {
        return Error(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalıdır.");
    }

    public override IdentityError PasswordRequiresNonAlphanumeric()
    {
        return Error(nameof(PasswordRequiresNonAlphanumeric), "Şifre en az bir özel karakter içermelidir.");
    }

    public override IdentityError PasswordRequiresDigit()
    {
        return Error(nameof(PasswordRequiresDigit), "Şifre en az bir rakam içermelidir.");
    }

    public override IdentityError PasswordRequiresLower()
    {
        return Error(nameof(PasswordRequiresLower), "Şifre en az bir küçük harf içermelidir.");
    }

    public override IdentityError PasswordRequiresUpper()
    {
        return Error(nameof(PasswordRequiresUpper), "Şifre en az bir büyük harf içermelidir.");
    }

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
    {
        return Error(nameof(PasswordRequiresUniqueChars), $"Şifre en az {uniqueChars} farklı karakter içermelidir.");
    }

    public override IdentityError RecoveryCodeRedemptionFailed()
    {
        return Error(nameof(RecoveryCodeRedemptionFailed), "Kurtarma kodu kullanılamadı.");
    }

    private static IdentityError Error(string code, string description)
    {
        return new IdentityError
        {
            Code = code,
            Description = description
        };
    }
}
