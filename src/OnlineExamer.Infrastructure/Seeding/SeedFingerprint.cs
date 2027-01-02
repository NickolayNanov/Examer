using System.Security.Cryptography;
using System.Text;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>
/// Recognizes the exams that came with the site in databases that did not keep that. An exam with any other wording, or with
/// points for an open question, which those databases could not have, was made or changed by an admin.
/// </summary>
internal static class SeedFingerprint
{
    /// <summary>The twelve exams of the first version. Their texts are not quite the ones in the files of today.</summary>
    private static readonly HashSet<string> FirstVersion =
    [
        "7C8DE0BA05A0779E79FEBC331DCE8371FBCA4894C19F4FF4D3309DCECBF3CCD5",
        "C828B79A289C35870595FF2A8ED2869673E22E474870960142F43E818A02E9FF",
        "D503B5CD0E5E8F3CD18D40009B70B7B209CA7A73EF9E8F64FE913AE02E82E500",
        "B88810CD0A8692B7BCC5E1593ED9282F4D22EF211903C69CA77CFE612D87F42F",
        "1E2BAD64A2CA0A30B0F5E14C3749D4954A5F04617E01137E0C094D41E58F127B",
        "B3E957F6A4F39A5FA9B475B855E226097EC370E0B60AC57F05BA1E920159D3DE",
        "A0F8DD9D7EEE27879700FE851D3485FA7C5023A31A21718D5C78BD08A4B60B1D",
        "3887A422F1A2A999430018CC9370020605B430886606E0BBFF2C6148C850761F",
        "3A900148205AC7D01B7E4925953321D05384C93557D25D0C84188964807C2731",
        "FC23248B291A79AE73E32A9757E6CC18879756798E51EE6DC0D2766A68B61C83",
        "90564C48134534D3501B778595E6FF6456B566B0BDFFACD680B4E36F45AF4862",
        "9876FE31AA67D070CEA9C430BFEA861B4C7764EFBE0468E5BAB05CD71DB5BFB5",
    ];

    /// <param name="source">
    /// The exam from the file, if the file was loaded into this database before. Without that, an exam with the same wording
    /// was imported by an admin.
    /// </param>
    public static bool IsSeed(Exam exam, Exam? source)
    {
        var fingerprint = Of(exam);
        return !exam.Questions.Any(question => question.IsText)
            && (FirstVersion.Contains(fingerprint) || (source is not null && fingerprint == Of(source)));
    }

    private static string Of(Exam exam)
    {
        var texts = exam.Questions
            .OrderBy(question => question.Number)
            .SelectMany(question => question.Options
                .OrderBy(option => option.Position)
                .Select(option => option.Text)
                .Prepend(question.ImageUrl ?? "")
                .Prepend(question.Text));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', texts))));
    }
}
