using System.Text;
using System.Text.RegularExpressions;

namespace OnlineExamer.Domain;

/// <summary>Compares written answers without the differences that do not matter.</summary>
internal static partial class AnswerNormalizer
{
    private const int MaxVariants = 64;

    private static readonly Dictionary<char, char> LookAlikes =
        "авекмнорстухіјѕ".Zip("abekmhopctyxijs").ToDictionary(pair => pair.First, pair => pair.Second);

    /// <summary>
    /// Brings two spellings of the same answer together: case, spaces, quotes, punctuation, decimal commas, and letters
    /// that look the same in Cyrillic and Latin. Spelling mistakes stay mistakes, because some questions are about them.
    /// </summary>
    public static string Normalize(string text)
    {
        text = text.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
        text = DecimalComma().Replace(text, ".");
        text = Dashes().Replace(text, "-");
        text = Punctuation().Replace(text, " ");
        text = Spaces().Replace(text, " ").Trim();
        text = SpaceAroundSign().Replace(text, "$1");
        text = SpaceBeforeUnit().Replace(text, "");
        text = YearSuffix().Replace(text, "$1");
        text = OnlyBrackets().Replace(text, "$1");
        return string.Concat(text.Select(letter => LookAlikes.GetValueOrDefault(letter, letter)));
    }

    /// <summary>
    /// "if/whether he (ever) came" stands for four answers. Only words in brackets can be left out: the brackets in
    /// "(2) (4)", "c(B2)" or "SUM()" belong to the answer.
    /// </summary>
    public static HashSet<string> Expand(string variant)
    {
        var all = new HashSet<string>(StringComparer.Ordinal) { variant };
        foreach (var text in new[] { OptionalWords().Replace(variant, " "), variant.Replace("(", "", StringComparison.Ordinal).Replace(")", "", StringComparison.Ordinal) })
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

    /// <summary>"(2)" is the same as "2".</summary>
    [GeneratedRegex(@"^\(([^()]+)\)$")]
    private static partial Regex OnlyBrackets();

    /// <summary>Brackets after a space that have a word of at least three letters and no digits.</summary>
    [GeneratedRegex(@"(?<=^|\s)\((?=[^()]*\p{L}{3})[^()\d]*\)")]
    private static partial Regex OptionalWords();

    [GeneratedRegex(@"^[^\d/]{2,}(?:/[^\d/]{2,})+$")]
    private static partial Regex WordsWithSlash();
}
