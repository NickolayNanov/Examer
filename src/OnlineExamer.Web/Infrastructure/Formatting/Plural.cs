namespace OnlineExamer.Web.Infrastructure.Formatting;

public static class Plural
{
    public static string Exams(int count) => count switch
    {
        0 => "Все още няма изпити",
        1 => "1 изпит",
        _ => $"{count} изпита",
    };

    public static string Questions(int count) => count == 1 ? "1 въпрос" : $"{count} въпроса";

    public static string Points(int count) => count == 1 ? "1 точка" : $"{count} точки";

    public static string Answers(int count) => count == 1 ? "1 отговор" : $"{count} отговора";
}
