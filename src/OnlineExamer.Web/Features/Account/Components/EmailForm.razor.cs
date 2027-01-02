using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Common;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Components;

public sealed partial class EmailForm
{
    private IReadOnlyList<string> errors = [];
    private bool isSent;

    [Parameter, EditorRequired] public string Title { get; set; } = "";

    [Parameter, EditorRequired] public string Description { get; set; } = "";

    [Parameter, EditorRequired] public string SentMessage { get; set; } = "";

    [Parameter, EditorRequired] public Func<string, Task<Result>> SendAsync { get; set; } = null!;

    [SupplyParameterFromForm] private EmailModel Input { get; set; } = null!;

    protected override void OnInitialized() => Input ??= new();

    private async Task SubmitAsync()
    {
        var result = await SendAsync(Input.Email!);
        isSent = result.Succeeded;
        errors = result.Error is null ? [] : [result.Error];
    }
}
