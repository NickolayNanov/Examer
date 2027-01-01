using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Web.Features.Exams;

public sealed partial class SolveExam(
    IAttemptService attempts, NavigationManager navigation, ILogger<SolveExam> logger)
{
    private readonly Dictionary<int, HashSet<int>> selected = [];
    private readonly HashSet<int> unsaved = [];

    /// <summary>Saves run one at a time, so a slow earlier save can't overwrite a later one.</summary>
    private readonly SemaphoreSlim saveLock = new(1, 1);

    private bool confirming;
    private bool submitting;
    private string? saveError;

    [Parameter] public string Subject { get; set; } = "";

    [Parameter] public string Exam { get; set; } = "";

    /// <summary>
    /// Carried from the first render to the live connection, so the exam is loaded once. After a long disconnect it is
    /// loaded again, because this copy does not have the answers picked since then.
    /// </summary>
    [PersistentState(RestoreBehavior = RestoreBehavior.SkipLastSnapshot)] public OpenAttempt? Attempt { get; set; }

    private int ChoiceCount => Attempt!.Questions.Count(question => question.Options.Count > 0);

    private int AnsweredCount => selected.Values.Count(options => options.Count > 0);

    private string SaveStatus => saveError is not null ? "Незапазени отговори"
        : unsaved.Count > 0 ? "Запазване..."
        : AnsweredCount > 0 ? "Всичко е запазено"
        : "";

    protected override async Task OnInitializedAsync()
    {
        Attempt ??= await attempts.StartOrResumeAsync(Subject, Exam);
        if (Attempt is null)
        {
            navigation.NotFound();
            return;
        }

        foreach (var question in Attempt.Questions)
        {
            selected[question.Id] = [.. question.SelectedOptionIds];
        }
    }

    private static string Anchor(OpenQuestion question) => $"question-{question.Id}";

    private bool IsSelected(OpenQuestion question, OpenOption option) => selected[question.Id].Contains(option.Id);

    private string NavigatorClass(OpenQuestion question) => selected[question.Id].Count > 0
        ? "bg-brand-600 text-white"
        : "bg-slate-100 text-slate-700 hover:bg-slate-200";

    private string NavigatorLabel(OpenQuestion question) =>
        $"Въпрос {question.Number}{(selected[question.Id].Count > 0 ? ", отговорен" : "")}";

    private async Task PickAsync(OpenQuestion question, OpenOption option, bool isPicked)
    {
        var options = selected[question.Id];
        if (question.Type == QuestionType.SingleChoice)
        {
            options.Clear();
        }

        if (isPicked)
        {
            options.Add(option.Id);
        }
        else
        {
            options.Remove(option.Id);
        }

        unsaved.Add(question.Id);
        await SaveAsync();
    }

    /// <summary>Saves everything that is not saved yet, including answers whose earlier save failed.</summary>
    private async Task<bool> SaveAsync()
    {
        await saveLock.WaitAsync();
        try
        {
            while (unsaved.Count > 0)
            {
                var questionId = unsaved.First();
                var options = selected[questionId].ToArray();
                var result = await attempts.SaveAnswerAsync(Attempt!.Id, questionId, options);
                if (!result.Succeeded)
                {
                    saveError = result.Error;
                    return false;
                }

                // The student may have picked something else during the save. Then it goes around again.
                if (selected[questionId].SetEquals(options))
                {
                    unsaved.Remove(questionId);
                }
            }

            saveError = null;
            return true;
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            logger.LogError(exception, "An answer could not be saved for attempt {AttemptId}.", Attempt!.Id);
            saveError = "Отговорът не беше запазен. Ще опитаме отново при следващия избор или при предаване.";
            return false;
        }
        finally
        {
            saveLock.Release();
        }
    }

    private async Task SubmitAsync()
    {
        submitting = true;
        try
        {
            if (!await SaveAsync())
            {
                return;
            }

            Result result = await attempts.SubmitAsync(Attempt!.Id);
            if (result.Succeeded)
            {
                navigation.NavigateTo($"ExamResults/{Attempt.Id}");
            }
            else
            {
                saveError = result.Error;
            }
        }
        catch (Exception exception) when (exception is not UnauthorizedAccessException)
        {
            logger.LogError(exception, "Attempt {AttemptId} could not be submitted.", Attempt!.Id);
            saveError = "Изпитът не беше предаден. Отговорите ви са запазени. Опитайте отново.";
        }
        finally
        {
            submitting = false;
        }
    }
}
