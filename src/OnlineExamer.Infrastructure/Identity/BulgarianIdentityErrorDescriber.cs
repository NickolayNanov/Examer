using Microsoft.AspNetCore.Identity;

namespace OnlineExamer.Infrastructure.Identity;

internal sealed class BulgarianIdentityErrorDescriber : IdentityErrorDescriber
{
    public const string InvalidLink = "Връзката е невалидна или е изтекла. Поискайте нова.";

    public override IdentityError DefaultError() => Error(nameof(DefaultError), "Възникна грешка. Опитайте отново.");

    public override IdentityError ConcurrencyFailure() =>
        Error(nameof(ConcurrencyFailure), "Данните бяха променени междувременно. Опитайте отново.");

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), $"Потребителското име „{userName}“ е заето.");

    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "Потребителското име може да съдържа само латински букви и цифри.");

    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), "Вече има профил с тази е-поща.");

    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Невалидна е-поща.");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Паролата трябва да е поне {length} символа.");

    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Грешна текуща парола.");

    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), InvalidLink);

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
