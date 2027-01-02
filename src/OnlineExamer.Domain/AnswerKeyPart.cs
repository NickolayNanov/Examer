using System.Text.RegularExpressions;

namespace OnlineExamer.Domain;

/// <summary>The accepted answers to one part of a question.</summary>
public sealed partial class AnswerKeyPart
{
    private readonly IReadOnlyList<HashSet<string>> accepted;

    internal AnswerKeyPart(string label, IReadOnlyList<string[]> items, bool isOrdered)
    {
        Label = label;
        Items = items;
        IsOrdered = isOrdered;
        accepted = [.. items.Select(variants => variants.SelectMany(AnswerNormalizer.Expand).ToHashSet(StringComparer.Ordinal))];
    }

    /// <summary>Such as "А", or empty when the question has one part.</summary>
    public string Label { get; }

    /// <summary>The answers that are needed, each with its equally good variants.</summary>
    public IReadOnlyList<string[]> Items { get; }

    public bool IsOrdered { get; }

    internal int CountRight(string answer)
    {
        if (Items.Count == 1)
        {
            return IsAccepted(accepted[0], answer) ? 1 : 0;
        }

        // It is not known how the student separates the answers. A comma or "и" can also be a part of an answer.
        return new[] { answer, And().Replace(answer, "\n") }
            .SelectMany(text => new[] { ";\n", ",;\n", ",;\n " }.Select(separators =>
                text.Split(separators.ToCharArray(), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
            .Max(CountRight);
    }

    internal string Describe()
    {
        var text = string.Join(IsOrdered ? ", после " : "; ", Items.Select(variants => string.Join(" или ", variants)));
        return Label.Length == 0 ? text : $"{Label}) {text}";
    }

    private int CountRight(string[] answers)
    {
        if (IsOrdered)
        {
            return answers.Length == Items.Count && answers.Zip(accepted).All(pair => IsAccepted(pair.Second, pair.First)) ? Items.Count : 0;
        }

        // Writing more answers than asked for must not help.
        if (answers.Length > Items.Count)
        {
            return 0;
        }

        return CountMatches(answers);
    }

    /// <summary>
    /// The most answers that can each have an item of their own. An answer can fit several items, so an earlier one moves
    /// to another item when that makes room for the next.
    /// </summary>
    private int CountMatches(string[] answers)
    {
        var answerOfItem = new string?[Items.Count];
        return answers.Count(answer => FindItem(answer, []));

        bool FindItem(string answer, HashSet<int> tried)
        {
            for (var item = 0; item < answerOfItem.Length; item++)
            {
                if (IsAccepted(accepted[item], answer)
                    && tried.Add(item)
                    && (answerOfItem[item] is not { } earlier || FindItem(earlier, tried)))
                {
                    answerOfItem[item] = answer;
                    return true;
                }
            }

            return false;
        }
    }

    private static bool IsAccepted(HashSet<string> variants, string answer)
    {
        var text = AnswerNormalizer.Normalize(answer);
        return text.Length > 0 && (variants.Contains(text) || variants.Contains(VariableName().Replace(text, "")));
    }

    [GeneratedRegex(@"\s+(?:и|and|und|et|y|e)\s+")]
    private static partial Regex And();

    [GeneratedRegex(@"^[a-zа-я]=(?=.)")]
    private static partial Regex VariableName();
}
