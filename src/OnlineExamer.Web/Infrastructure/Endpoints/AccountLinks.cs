using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using OnlineExamer.Application.Accounts;

namespace OnlineExamer.Web.Infrastructure.Endpoints;

/// <summary>Uses the address in the settings, because a visitor can forge the one in the request.</summary>
internal sealed class AccountLinks(IConfiguration configuration, NavigationManager navigation) : IAccountLinks
{
    public string ConfirmEmail(string userId, string token, string? returnUrl) =>
        Create("ConfirmEmail", new() { ["UserId"] = userId, ["Token"] = token, ["ReturnUrl"] = returnUrl });

    public string ResetPassword(string userId, string token) =>
        Create("ResetPassword", new() { ["UserId"] = userId, ["Token"] = token });

    private string Create(string page, Dictionary<string, string?> query) =>
        QueryHelpers.AddQueryString($"{SiteAddress.Get(configuration, navigation.BaseUri)}/Authentication/{page}", query);
}
