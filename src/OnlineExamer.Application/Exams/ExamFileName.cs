using System.Globalization;
using System.Text;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

/// <summary>
/// An exam file is named after its subject and year, such as "География_2019.xlsx", and its edition if it is not the main
/// exam of that year, such as "География_2019_август.xlsx".
/// </summary>
public static class ExamFileName
{
    public static bool TryParse(string fileName, out string subject, out int year, out string edition)
    {
        subject = "";
        year = 0;
        edition = "";

        // macOS can send "й" as two characters, which would not match the name in the database.
        var name = Path.GetFileNameWithoutExtension(fileName).Normalize(NormalizationForm.FormC);
        var parts = name.Split('_', StringSplitOptions.TrimEntries);
        if (parts.Length is not (2 or 3) || parts.Contains("") || !Path.GetExtension(fileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        subject = parts[0];
        edition = parts.Length == 3 ? parts[2] : "";
        return edition.Length <= Exam.EditionMaxLength
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out year);
    }
}
