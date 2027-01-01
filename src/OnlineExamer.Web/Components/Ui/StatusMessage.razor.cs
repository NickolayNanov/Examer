using OnlineExamer.Application.Common;

namespace OnlineExamer.Web.Components.Ui;

public sealed partial class StatusMessage
{
    private AlertKind kind;
    private string? text;

    public void Show(Result result, string success)
    {
        kind = result.Succeeded ? AlertKind.Success : AlertKind.Error;
        text = result.Error ?? success;
        StateHasChanged();
    }

    public void Clear()
    {
        text = null;
        StateHasChanged();
    }
}
