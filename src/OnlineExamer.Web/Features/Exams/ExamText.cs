namespace OnlineExamer.Web.Features.Exams;

internal static class ExamText
{
    /// <summary>Subject names start with a capital letter only at the beginning, as in "матура по български език".</summary>
    public static string InSentence(string subjectName) => char.ToLowerInvariant(subjectName[0]) + subjectName[1..];
}
