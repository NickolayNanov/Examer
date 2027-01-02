using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Application.Subjects;
using OnlineExamer.Application.Subjects.Models;
using OnlineExamer.Domain;
using OnlineExamer.Web.Components.Ui;
using OnlineExamer.Web.Features.Admin.Models;
using OnlineExamer.Web.Infrastructure.Formatting;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class CreateExam(ISubjectService subjectService, IExamAdminService examAdmin, TimeProvider time)
{
    private readonly List<QuestionDraft> questions = [];
    private IReadOnlyList<SubjectSummary> subjects = [];
    private StatusMessage status = null!;
    private QuestionFormModel editedQuestion = new();
    private int? editedIndex;
    private int subjectId;
    private int year;
    private bool editing;
    private bool busy;

    private int CurrentYear => time.GetUtcNow().Year;

    protected override async Task OnInitializedAsync()
    {
        year = CurrentYear;
        subjects = await subjectService.ListAsync();
    }

    private static string Describe(QuestionDraft question) => question.Type switch
    {
        QuestionType.SingleChoice => $"Един верен отговор, {Plural.Points(question.Points)}",
        QuestionType.MultipleChoice => $"Няколко верни отговора, {Plural.Points(question.Points)}",
        QuestionType.Open when question.Points > 0 => $"Свободен отговор, {Plural.Points(question.Points)}",
        QuestionType.Open => "Свободен отговор на лист",
        _ => "Текст за четене",
    };

    private void Edit(int? index)
    {
        editedIndex = index;
        editedQuestion = index is null ? new() : QuestionFormModel.From(questions[index.Value]);
        editing = true;
    }

    private void Save(QuestionDraft question)
    {
        if (editedIndex is { } index)
        {
            questions[index] = question;
        }
        else
        {
            questions.Add(question);
        }

        editing = false;
    }

    private async Task CreateAsync()
    {
        busy = true;
        try
        {
            var result = await examAdmin.CreateAsync(new ExamDraft(subjectId, year, questions));
            var subject = subjects.FirstOrDefault(subject => subject.Id == subjectId)?.Name;
            status.Show(result, $"Изпитът по {subject} за {year} г. беше създаден.");
            if (result.Succeeded)
            {
                questions.Clear();
            }
        }
        finally
        {
            busy = false;
        }
    }
}
