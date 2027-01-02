namespace OnlineExamer.Tests;

/// <summary>The past exams in the repository. They are not part of the app, so the tests read them from their folder.</summary>
public static class ExamFolder
{
    public static string Path { get; } = Find();

    public static IReadOnlyList<string> Files { get; } = [.. Directory.EnumerateFiles(Path, "*.xlsx")];

    public static string File(string name) => System.IO.Path.Combine(Path, name);

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var exams = System.IO.Path.Combine(folder.FullName, "data", "exams");
            if (Directory.Exists(exams))
            {
                return exams;
            }
        }

        throw new DirectoryNotFoundException("The folder data/exams was not found above the tests.");
    }
}
