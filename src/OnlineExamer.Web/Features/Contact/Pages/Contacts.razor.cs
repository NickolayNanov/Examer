using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Contact;
using OnlineExamer.Application.Contact.Models;
using OnlineExamer.Web.Features.Contact.Models;

namespace OnlineExamer.Web.Features.Contact.Pages;

public sealed partial class Contacts(IContactService contactService)
{
    private bool sent;
    private string? error;

    [SupplyParameterFromForm] private ContactFormModel Input { get; set; } = null!;

    protected override void OnInitialized() => Input ??= new();

    private async Task SendAsync()
    {
        var result = await contactService.SendAsync(new ContactMessage(Input.Name!, Input.Email!, Input.Subject!, Input.Message!));
        sent = result.Succeeded;
        error = result.Error;
    }
}
