namespace OnlineExamer.Web.Features.Exams;

public static class AnswerLetters
{
    private const string Letters = "АБВГДЕЖЗИК";

    public static string For(int index) => index < Letters.Length ? Letters[index].ToString() : $"{index + 1}";
}
