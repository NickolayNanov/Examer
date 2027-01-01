using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace OnlineExamer.Web.Components.Ui;

public sealed partial class Modal(IJSRuntime js) : IAsyncDisposable
{
    private readonly string titleId = $"title-{Guid.NewGuid():N}";
    private ElementReference dialog;
    private IJSObjectReference? module;
    private bool shown;

    [Parameter] public bool Open { get; set; }

    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    [Parameter, EditorRequired] public string Title { get; set; } = "";

    [Parameter] public bool Wide { get; set; }

    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Open == shown)
        {
            return;
        }

        shown = Open;
        try
        {
            module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/modal.js");
            await module.InvokeVoidAsync(shown ? "show" : "close", dialog);
        }
        catch (JSDisconnectedException)
        {
            // The browser is already gone.
        }
    }

    private Task CloseAsync() => Open ? OpenChanged.InvokeAsync(false) : Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            try
            {
                await module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The browser is already gone.
            }
        }
    }
}
