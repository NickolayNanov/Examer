using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

public static class ExamFactory
{
    /// <summary>Builds an exam from questions that passed <see cref="QuestionDraftValidator"/>.</summary>
    public static Exam Create(Subject subject, int year, IEnumerable<QuestionDraft> questions, DateTime now)
    {
        var exam = new Exam(subject, year, now);
        foreach (var question in questions)
        {
            exam.AddQuestion(QuestionDraftValidator.ToQuestion(question));
        }

        return exam;
    }
}
