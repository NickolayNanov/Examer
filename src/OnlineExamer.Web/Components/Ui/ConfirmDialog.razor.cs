using Microsoft.AspNetCore.Components;

namespace OnlineExamer.Web.Components.Ui;

public sealed partial class ConfirmDialog
{
    private bool busy;

    [Parameter] public bool Open { get; set; }

    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    [Parameter, EditorRequired] public string Title { get; set; } = "";

    [Parameter] public string ConfirmText { get; set; } = "Потвърди";

    [Parameter] public ButtonVariant Variant { get; set; } = ButtonVariant.Danger;

    [Parameter, EditorRequired] public EventCallback OnConfirm { get; set; }

    [Parameter] public RenderFragment? ChildContent { get; set; }

    private async Task ConfirmAsync()
    {
        busy = true;
        try
        {
            await OnConfirm.InvokeAsync();
        }
        finally
        {
            busy = false;
        }

        await OpenChanged.InvokeAsync(false);
    }
}
