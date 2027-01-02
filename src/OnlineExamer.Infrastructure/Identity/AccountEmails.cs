using Microsoft.AspNetCore.Identity;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Infrastructure.Identity;

/// <summary>Writes and sends the emails about an account.</summary>
internal sealed class AccountEmails(
    UserManager<ApplicationUser> userManager, IAccountLinks links, IEmailSender sender, EmailCooldown cooldown)
{
    private const string Ending = "Връзката важи 24 часа. Ако не сте искали това писмо, просто го изтрийте.";

    public async Task<Result> SendConfirmationAsync(ApplicationUser user, string? returnUrl, CancellationToken cancellationToken)
    {
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var message = new EmailMessage(
            user.Email!,
            "Потвърдете е-пощата си",
            $"Здравейте, {user.UserName}!\n\nПотвърдете адреса си, за да влезете в Матурник. {Ending}")
        {
            Link = new EmailLink("Потвърждаване на е-пощата", links.ConfirmEmail(user.Id, token, returnUrl)),
        };
        return await SendOnceAsync("confirmation", user, message, cancellationToken);
    }

    public async Task<Result> SendPasswordResetAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var message = new EmailMessage(
            user.Email!,
            "Нова парола за Матурник",
            $"Здравейте, {user.UserName}!\n\nОт връзката по-долу можете да зададете нова парола. {Ending}")
        {
            Link = new EmailLink("Задаване на нова парола", links.ResetPassword(user.Id, token)),
        };
        return await SendOnceAsync("password", user, message, cancellationToken);
    }

    private async Task<Result> SendOnceAsync(
        string purpose, ApplicationUser user, EmailMessage message, CancellationToken cancellationToken)
    {
        if (cooldown.IsActive(purpose, user.Id))
        {
            return Result.Success;
        }

        var result = await sender.SendAsync(message, cancellationToken);
        if (result.Succeeded)
        {
            cooldown.Start(purpose, user.Id);
        }

        return result;
    }
}
