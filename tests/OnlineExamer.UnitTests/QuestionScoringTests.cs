using System.Reflection;
using OnlineExamer.Domain;

namespace OnlineExamer.UnitTests;

public class QuestionScoringTests
{
    private static readonly DateTime Now = new(2026, 5, 20, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(new[] { 2 }, 3)]
    [InlineData(new[] { 1 }, 0)]
    [InlineData(new int[0], 0)]
    public void Single_choice_gives_all_points_or_none(int[] selected, int expected)
    {
        var question = WithIds(Question.Choice(QuestionType.SingleChoice, "?", 3, [("a", false), ("b", true), ("c", false)]));

        Assert.Equal(expected, question.Score(selected));
    }

    [Theory]
    [InlineData(new[] { 1, 3 }, 2)]
    [InlineData(new[] { 3, 1 }, 2)]
    [InlineData(new[] { 1 }, 0)]
    [InlineData(new[] { 1, 2, 3 }, 0)]
    [InlineData(new[] { 2 }, 0)]
    [InlineData(new int[0], 0)]
    public void Multiple_choice_needs_exactly_the_correct_set(int[] selected, int expected)
    {
        var question = WithIds(Question.Choice(QuestionType.MultipleChoice, "?", 2, [("a", true), ("b", false), ("c", true)]));

        Assert.Equal(expected, question.Score(selected));
    }

    [Fact]
    public void Open_questions_and_reading_texts_never_give_points()
    {
        Assert.Equal(0, Question.Open("?").Score([]));
        Assert.Equal(0, Question.ReadingText("?").Score([]));
    }

    [Fact]
    public void Submitting_adds_up_the_points_and_can_happen_only_once()
    {
        var exam = new Exam(new Subject("Математика", "math"), 2020, "", Now);
        exam.AddQuestion(WithIds(Question.Choice(QuestionType.SingleChoice, "?", 3, [("a", true), ("b", false)]), 1));
        exam.AddQuestion(WithIds(Question.Choice(QuestionType.SingleChoice, "?", 2, [("a", true), ("b", false)]), 2));
        exam.AddQuestion(WithIds(Question.Open("?"), 3));
        var attempt = new Attempt("student", 1, Now);
        attempt.Answers.Add(new AttemptAnswer(1, questionId: 1, optionId: 1));
        attempt.Answers.Add(new AttemptAnswer(1, questionId: 2, optionId: 2));

        attempt.Submit(exam, Now);

        Assert.Equal((3, 5, Now), (attempt.Score, attempt.MaxScore, attempt.SubmittedAt));
        Assert.Throws<InvalidOperationException>(() => attempt.Submit(exam, Now));
    }

    [Fact]
    public void Written_answers_count_when_the_site_or_the_student_has_given_the_points()
    {
        var exam = new Exam(new Subject("Математика", "math"), 2020, "", Now);
        exam.AddQuestion(WithIds(Question.Open("2 + 2?", 2, "4", "4"), 1));
        exam.AddQuestion(WithIds(Question.Open("Защо?", 5, null, "Защото."), 2));
        exam.AddQuestion(WithIds(Question.Open("Защо не?", 3, null, "Защото не."), 3));
        var attempt = new Attempt("student", 1, Now);
        attempt.Texts.Add(new AttemptText(1, questionId: 1, ["4"]));
        attempt.Texts.Add(new AttemptText(1, questionId: 2, ["Така"]));

        Assert.Throws<InvalidOperationException>(() => attempt.Assess(exam.Questions[1], 4));
        attempt.Submit(exam, Now);
        Assert.Equal((2, 5), (attempt.Score, attempt.MaxScore)); // The second one waits, the third one is empty.

        attempt.Assess(exam.Questions[1], 4);
        Assert.Equal((6, 10), (attempt.Score, attempt.MaxScore));
        attempt.Assess(exam.Questions[1], 1);
        attempt.Assess(exam.Questions[0], 1);
        Assert.Equal((2, 10), (attempt.Score, attempt.MaxScore));

        Assert.Throws<ArgumentOutOfRangeException>(() => attempt.Assess(exam.Questions[1], 6));
        Assert.Throws<InvalidOperationException>(() => attempt.Assess(exam.Questions[2], 1));
    }

    [Theory]
    [InlineData(QuestionType.SingleChoice, true, true)]
    [InlineData(QuestionType.SingleChoice, false, false)]
    [InlineData(QuestionType.MultipleChoice, false, false)]
    public void A_question_with_the_wrong_number_of_correct_options_is_refused(QuestionType type, bool first, bool second) =>
        Assert.Throws<ArgumentException>(() => Question.Choice(type, "?", 1, [("a", first), ("b", second)]));

    /// <summary>The database normally gives the ids. Options get their position as id.</summary>
    private static Question WithIds(Question question, int id = 1)
    {
        SetId(question, id);
        question.Options.ForEach(option => SetId(option, option.Position));
        return question;
    }

    private static void SetId(object entity, int id) =>
        entity.GetType().GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
}
