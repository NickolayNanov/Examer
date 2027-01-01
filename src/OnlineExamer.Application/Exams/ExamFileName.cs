using System.Globalization;
using System.Text;

namespace OnlineExamer.Application.Exams;

/// <summary>An exam file is named after its subject and year, such as "География_2019.xlsx".</summary>
public static class ExamFileName
{
    public static bool TryParse(string fileName, out string subject, out int year)
    {
        subject = "";
        year = 0;

        // macOS can send "й" as two characters, which would not match the name in the database.
        var name = Path.GetFileNameWithoutExtension(fileName).Normalize(NormalizationForm.FormC);
        var separator = name.LastIndexOf('_');
        if (separator <= 0 || !Path.GetExtension(fileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        subject = name[..separator].Trim();
        return subject.Length > 0
            && int.TryParse(name[(separator + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out year);
    }
}
