using System.Text;
using System.Text.RegularExpressions;

namespace OnlineExamer.Domain;

/// <summary>
/// The accepted answers to an open question, one line for each part. A line may start with a label, such as "А) ".
/// " | " separates answers that are equally good, " ; " separates several answers in any order and " &gt; " several
/// answers in a fixed order. When a line has only a label, a person has to check the question.
/// </summary>
public sealed partial class AnswerKey
{
    private const int MaxVariants = 64;

    private AnswerKey(IReadOnlyList<Part> parts) => Parts = parts;

    public IReadOnlyList<Part> Parts { get; }

    /// <summary>Whether the site can give the points itself.</summary>
    public bool CanCheck => Parts.All(part => part.Items.Count > 0);

    public static AnswerKey Parse(string? text)
    {
        var lines = (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new AnswerKey(lines.Length == 0 ? [new Part("", [], false)] : [.. lines.Select(ParseLine)]);
    }

    /// <summary>The points for what the student wrote in each part. Every right item gives an equal share.</summary>
    public int Score(IReadOnlyList<string> answers, int points)
    {
        if (!CanCheck)
        {
            throw new InvalidOperationException("This question has to be checked by a person.");
        }

        var right = Parts.Select((part, index) => index < answers.Count ? part.CountRight(answers[index]) : 0).Sum();
        return (int)Math.Round((double)points * right / Parts.Sum(part => part.Items.Count), MidpointRounding.AwayFromZero);
    }

    /// <summary>The key as a person would write it.</summary>
    public string Describe() => string.Join('\n', Parts.Select(part => part.Describe()));

    private static Part ParseLine(string line)
    {
        var match = Label().Match(line);
        var label = match.Groups[1].Value;
        var body = line[match.Length..].Trim();
        var isOrdered = body.Contains(" > ", StringComparison.Ordinal);
        var items = body.Split(isOrdered ? " > " : " ; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.Split(" | ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(variants => variants.Length > 0)
            .ToList();
        return new Part(label, items, isOrdered);
    }

    /// <summary>
    /// Brings two spellings of the same answer together: case, spaces, quotes, punctuation, decimal commas, and letters
    /// that look the same in Cyrillic and Latin. Spelling mistakes stay mistakes, because some questions are about them.
    /// </summary>
    private static string Normalize(string text)
    {
        text = text.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
        text = DecimalComma().Replace(text, ".");
        text = Dashes().Replace(text, "-");
        text = Punctuation().Replace(text, " ");
        text = Spaces().Replace(text, " ").Trim();
        text = SpaceAroundSign().Replace(text, "$1");
        text = SpaceBeforeUnit().Replace(text, "");
        text = YearSuffix().Replace(text, "$1");
        return string.Concat(text.Select(letter => LookAlikes.GetValueOrDefault(letter, letter)));
    }

    /// <summary>"if/whether he (ever) came" stands for four answers.</summary>
    private static HashSet<string> Expand(string variant)
    {
        var all = new HashSet<string>(StringComparer.Ordinal) { variant };
        foreach (var text in new[] { Brackets().Replace(variant, " "), variant.Replace("(", "", StringComparison.Ordinal).Replace(")", "", StringComparison.Ordinal) })
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                all.Add(text);
            }
        }

        foreach (var text in all.ToList())
        {
            IEnumerable<string> built = [""];
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] choices = WordsWithSlash().IsMatch(word) ? [word, .. word.Split('/')] : [word];
                built = built.SelectMany(start => choices.Select(choice => start + " " + choice)).Take(MaxVariants).ToList();
            }

            all.UnionWith(built);
            var sides = text.Split('/');
            if (sides.Length > 1 && !text.Any(char.IsDigit) && sides.All(side => side.Trim().Length * 2 >= sides.Max(other => other.Trim().Length)))
            {
                all.UnionWith(sides);
            }
        }

        return [.. all.Select(Normalize).Where(text => text.Length > 0)];
    }

    private static readonly Dictionary<char, char> LookAlikes =
        "авекмнорстухіјѕ".Zip("abekmhopctyxijs").ToDictionary(pair => pair.First, pair => pair.Second);

    [GeneratedRegex(@"^([\p{L}\d]{1,2})\)(?:\s+|$)")]
    private static partial Regex Label();

    [GeneratedRegex(@"(?<=\d),(?=\d)")]
    private static partial Regex DecimalComma();

    [GeneratedRegex("[‐‑‒–—−]")]
    private static partial Regex Dashes();

    [GeneratedRegex("""["„“”«»'’‘`,;:!?…]|\.(?!\d)""")]
    private static partial Regex Punctuation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\s*([-+=*/⁄<>()→])\s*")]
    private static partial Regex SpaceAroundSign();

    [GeneratedRegex(@"(?<=\d) (?=[\p{L}%°])")]
    private static partial Regex SpaceBeforeUnit();

    [GeneratedRegex(@"(\d{3,4})г(?:од(?:ина)?)?$")]
    private static partial Regex YearSuffix();

    [GeneratedRegex(@"\([^()]*\)")]
    private static partial Regex Brackets();

    [GeneratedRegex(@"^[^\d/]{2,}(?:/[^\d/]{2,})+$")]
    private static partial Regex WordsWithSlash();

    [GeneratedRegex(@"^[a-zа-я]=(?=.)")]
    private static partial Regex VariableName();

    public sealed class Part
    {
        private readonly IReadOnlyList<HashSet<string>> accepted;

        internal Part(string label, IReadOnlyList<string[]> items, bool isOrdered)
        {
            Label = label;
            Items = items;
            IsOrdered = isOrdered;
            accepted = [.. items.Select(variants => variants.SelectMany(Expand).ToHashSet(StringComparer.Ordinal))];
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

            var left = accepted.ToList();
            return answers.Count(answer => left.FindIndex(variants => IsAccepted(variants, answer)) is >= 0 and var index && Remove(index));

            bool Remove(int index)
            {
                left.RemoveAt(index);
                return true;
            }
        }

        private static bool IsAccepted(HashSet<string> variants, string answer)
        {
            var text = Normalize(answer);
            return text.Length > 0 && (variants.Contains(text) || variants.Contains(VariableName().Replace(text, "")));
        }
    }

    [GeneratedRegex(@"\s+(?:и|and|und|et|y|e)\s+")]
    private static partial Regex And();
}
