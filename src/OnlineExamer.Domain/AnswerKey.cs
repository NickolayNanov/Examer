using System.Text.RegularExpressions;

namespace OnlineExamer.Domain;

/// <summary>
/// The accepted answers to an open question, one line for each part. A line may start with a label, such as "А) ".
/// " | " separates answers that are equally good, " ; " separates several answers in any order and " &gt; " several
/// answers in a fixed order. When a line has only a label, a person has to check the question.
/// </summary>
public sealed partial class AnswerKey
{
    private AnswerKey(IReadOnlyList<AnswerKeyPart> parts) => Parts = parts;

    public IReadOnlyList<AnswerKeyPart> Parts { get; }

    /// <summary>Whether the site can give the points itself.</summary>
    public bool CanCheck => Parts.All(part => part.Items.Count > 0);

    public static AnswerKey Parse(string? text)
    {
        var lines = (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new AnswerKey(lines.Length == 0 ? [new AnswerKeyPart("", [], false)] : [.. lines.Select(ParseLine)]);
    }

    /// <summary>The points for what the student wrote in each part.</summary>
    public int Score(IReadOnlyList<string> answers, int points) => PointsFor(Share(answers), points);

    /// <summary>How much of the answer is right, from 0 to 1. Every right item gives an equal share.</summary>
    internal double Share(IReadOnlyList<string> answers)
    {
        if (!CanCheck)
        {
            throw new InvalidOperationException("This question has to be checked by a person.");
        }

        var right = Parts.Select((part, index) => index < answers.Count ? part.CountRight(answers[index]) : 0).Sum();
        return (double)right / Parts.Sum(part => part.Items.Count);
    }

    /// <summary>Whole points. The inner rounding removes the tiny error of a share such as 1/6, so a half still goes up.</summary>
    internal static int PointsFor(double share, int points) =>
        (int)Math.Round(Math.Round(share * points, 9), MidpointRounding.AwayFromZero);

    /// <summary>The key as a person would write it.</summary>
    public string Describe() => string.Join('\n', Parts.Select(part => part.Describe()));

    private static AnswerKeyPart ParseLine(string line)
    {
        var match = Label().Match(line);
        var label = match.Groups[1].Value;
        var body = line[match.Length..].Trim();
        var isOrdered = body.Contains(" > ", StringComparison.Ordinal);
        var items = body.Split(isOrdered ? " > " : " ; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.Split(" | ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(variants => variants.Length > 0)
            .ToList();
        return new AnswerKeyPart(label, items, isOrdered);
    }

    [GeneratedRegex(@"^([\p{L}\d]{1,2})\)(?:\s+|$)")]
    private static partial Regex Label();
}
