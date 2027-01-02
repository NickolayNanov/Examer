using System.Text;
using System.Text.RegularExpressions;

namespace OnlineExamer.Domain;

/// <summary>Turns a Bulgarian name into a Latin one that is safe to use in an address.</summary>
public static partial class SlugGenerator
{
    private static readonly Dictionary<char, string> Letters = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ж'] = "zh", ['з'] = "z",
        ['и'] = "i", ['й'] = "y", ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o", ['п'] = "p",
        ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f", ['х'] = "h", ['ц'] = "ts", ['ч'] = "ch",
        ['ш'] = "sh", ['щ'] = "sht", ['ъ'] = "a", ['ь'] = "y", ['ю'] = "yu", ['я'] = "ya",
    };

    public static string Create(string name)
    {
        var slug = new StringBuilder();
        foreach (var letter in name.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant())
        {
            if (Letters.TryGetValue(letter, out var latin))
            {
                slug.Append(latin);
            }
            else if (char.IsAsciiLetterOrDigit(letter))
            {
                slug.Append(letter);
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        // The official spelling of "ия" at the end of a word is "ia", as in "Bulgaria".
        return WordEnd().Replace(slug.ToString().Trim('-'), "ia");
    }

    [GeneratedRegex(@"iya\b")]
    private static partial Regex WordEnd();
}
