using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace FoodBudget.Web.Localization;

/// <summary>
/// Provides localized ASP.NET Core Identity error messages via <see cref="IStringLocalizer{SharedResource}"/>.
/// </summary>
public sealed class LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer) : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = localizer["Identity_DefaultError"] };

    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = string.Format(localizer["Identity_DuplicateEmail"], email) };

    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = string.Format(localizer["Identity_DuplicateEmail"], userName) };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = string.Format(localizer["Identity_InvalidEmail"], email ?? string.Empty) };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = string.Format(localizer["Identity_PasswordTooShort"], length) };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = localizer["Identity_PasswordRequiresDigit"] };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = localizer["Identity_PasswordRequiresLower"] };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = localizer["Identity_PasswordRequiresUpper"] };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = localizer["Identity_PasswordRequiresNonAlphanumeric"] };

    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = localizer["Identity_PasswordMismatch"] };
}
