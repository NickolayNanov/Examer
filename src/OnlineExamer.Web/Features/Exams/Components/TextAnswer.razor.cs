using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Exams.Components;

public sealed partial class TextAnswer
{
    /// <summary>The id of the question on the page.</summary>
    [Parameter, EditorRequired] public string Id { get; set; } = "";

    [Parameter, EditorRequired] public IReadOnlyList<TextBox> Boxes { get; set; } = [];

    /// <summary>What the boxes hold. The component writes the changes here.</summary>
    [Parameter, EditorRequired] public string[] Texts { get; set; } = [];

    [Parameter] public EventCallback OnChange { get; set; }

    private string LabelledBy(TextBox box, string id) => box.Label.Length > 0 ? $"{Id}-text {id}-label" : $"{Id}-text";

    private Task ChangeAsync(int index, ChangeEventArgs args)
    {
        Texts[index] = args.Value as string ?? "";
        return OnChange.InvokeAsync();
    }
}
