using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Exams.Components;

public sealed partial class TextAnswer
{
    /// <summary>
    /// What the boxes show at first. They keep it, because a newer text from the server would come back while the student
    /// is already writing the next letters and delete them.
    /// </summary>
    private string[] firstTexts = [];

    /// <summary>The id of the question on the page.</summary>
    [Parameter, EditorRequired] public string Id { get; set; } = "";

    [Parameter, EditorRequired] public IReadOnlyList<TextBox> Boxes { get; set; } = [];

    /// <summary>What the boxes hold. The component writes the changes here.</summary>
    [Parameter, EditorRequired] public string[] Texts { get; set; } = [];

    /// <summary>The student is still typing.</summary>
    [Parameter] public EventCallback OnType { get; set; }

    /// <summary>The student changed a box and left it.</summary>
    [Parameter] public EventCallback OnFinish { get; set; }

    protected override void OnInitialized() => firstTexts = [.. Texts];

    private string LabelledBy(TextBox box, string id) => box.Label.Length > 0 ? $"{Id}-text {id}-label" : $"{Id}-text";

    private Task TypeAsync(int index, ChangeEventArgs args)
    {
        Texts[index] = args.Value as string ?? "";
        return OnType.InvokeAsync();
    }
}
