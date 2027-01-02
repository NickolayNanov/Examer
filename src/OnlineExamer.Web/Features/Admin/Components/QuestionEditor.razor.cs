using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Web.Features.Admin.Models;

namespace OnlineExamer.Web.Features.Admin.Components;

public sealed partial class QuestionEditor
{
    private IReadOnlyList<string> errors = [];

    [Parameter, EditorRequired] public QuestionFormModel Model { get; set; } = null!;

    [Parameter, EditorRequired] public EventCallback<QuestionDraft> OnSave { get; set; }

    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }

    private async Task SaveAsync()
    {
        var draft = Model.ToDraft();
        errors = QuestionDraftValidator.Validate(draft);
        if (errors.Count == 0)
        {
            await OnSave.InvokeAsync(draft);
        }
    }
}
