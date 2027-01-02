using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Web.Features.Exams.Components;

/// <summary>The questions of an exam. Every answer is saved over the live connection as soon as it is given.</summary>
public sealed partial class ExamForm(
    IAttemptService attempts, ICurrentUser currentUser, ExamRoom room, NavigationManager navigation, ILogger<ExamForm> logger)
{
    private static readonly TimeSpan TypingDelay = TimeSpan.FromSeconds(1);

    private readonly Dictionary<int, HashSet<int>> selected = [];
    private readonly Dictionary<int, string[]> written = [];
    private readonly HashSet<int> unsaved = [];

    /// <summary>Saves run one at a time, so a slow earlier save can't overwrite a later one.</summary>
    private readonly SemaphoreSlim saveLock = new(1, 1);

    private bool isInRoom;
    private bool isRoomFull;
    private bool isSaveScheduled;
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

    private int AnswerableCount => Attempt!.Questions.Count(question => question.Options.Count > 0 || question.Boxes.Count > 0);

    private int AnsweredCount => Attempt!.Questions.Count(IsAnswered);

    private string SaveStatus => saveError is not null ? "Незапазени отговори"
        : unsaved.Count > 0 ? "Запазване..."
        : AnsweredCount > 0 ? "Всичко е запазено"
        : "";

    public void Dispose()
    {
        if (isInRoom)
        {
            room.Leave();
        }
    }

    protected override async Task OnInitializedAsync()
    {
        // The first render, before the browser connects, only has a reservation.
        if (RendererInfo.IsInteractive)
        {
            var user = await currentUser.RequireUserAsync();
            isInRoom = room.TryEnter(user.Id);
            isRoomFull = !isInRoom;
            if (isRoomFull)
            {
                return;
            }
        }

        Attempt ??= await attempts.StartOrResumeAsync(Subject, Exam);
        if (Attempt is null)
        {
            navigation.NotFound();
            return;
        }

        foreach (var question in Attempt.Questions)
        {
            selected[question.Id] = [.. question.SelectedOptionIds];
            written[question.Id] = [.. question.Boxes.Select(box => box.Text)];
        }
    }

    private static string Anchor(OpenQuestion question) => $"question-{question.Id}";

    private bool IsAnswered(OpenQuestion question) =>
        selected[question.Id].Count > 0 || written[question.Id].Any(text => !string.IsNullOrWhiteSpace(text));

    private bool IsSelected(OpenQuestion question, OpenOption option) => selected[question.Id].Contains(option.Id);

    private string NavigatorClass(OpenQuestion question) => IsAnswered(question)
        ? "bg-brand-600 text-white"
        : "bg-slate-100 text-slate-700 hover:bg-slate-200";

    private string NavigatorLabel(OpenQuestion question) =>
        $"Въпрос {question.Number}{(IsAnswered(question) ? ", отговорен" : "")}";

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

        await SaveAsync(question);
    }

    /// <summary>While the student types, everything is saved once a second and not at every letter.</summary>
    private async Task SaveSoonAsync(OpenQuestion question)
    {
        unsaved.Add(question.Id);
        if (isSaveScheduled)
        {
            return;
        }

        isSaveScheduled = true;
        await Task.Delay(TypingDelay);
        isSaveScheduled = false;
        if (!submitting)
        {
            await SaveAsync();
        }
    }

    private async Task SaveAsync(OpenQuestion question)
    {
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
                var texts = written[questionId].ToArray();
                var result = texts.Length > 0
                    ? await attempts.SaveTextAsync(Attempt!.Id, questionId, texts)
                    : await attempts.SaveAnswerAsync(Attempt!.Id, questionId, options);
                if (!result.Succeeded)
                {
                    saveError = result.Error;
                    return false;
                }

                // The student may have changed the answer during the save. Then it goes around again.
                if (selected[questionId].SetEquals(options) && written[questionId].SequenceEqual(texts))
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
            saveError = "Отговорът не беше запазен. Ще опитаме отново при следващия отговор или при предаване.";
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
