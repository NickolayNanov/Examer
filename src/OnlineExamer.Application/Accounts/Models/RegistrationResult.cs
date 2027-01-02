using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Accounts.Models;

/// <summary>The account can exist although its email was not sent. Then the student has to ask for a new one.</summary>
public sealed record RegistrationResult(string? Error, bool IsEmailSent) : Result(Error);
