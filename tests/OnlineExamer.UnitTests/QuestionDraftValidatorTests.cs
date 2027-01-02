using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Domain;

namespace OnlineExamer.UnitTests;

public class QuestionDraftValidatorTests
{
    private static readonly QuestionDraft Valid =
        new(QuestionType.SingleChoice, "Въпрос", 1, [new("a", true), new("b", false)]);

    public static TheoryData<QuestionDraft> InvalidDrafts =>
    [
        Valid with { Text = " " },
        Valid with { Points = 0 },
        Valid with { Points = Question.MaxPoints + 1 },
        Valid with { Options = [new("a", true)] },
        Valid with { Options = [new("a", true), new("", false)] },
        Valid with { Options = [new("a", true), new("b", true)] },
        Valid with { Options = [new("a", false), new("b", false)] },
        Valid with { Type = QuestionType.MultipleChoice, Options = [new("a", false), new("b", false)] },
        Valid with { ImageUrl = "http://example.com/a.png" },
        Valid with { ImageUrl = "javascript:alert(1)" },
    ];

    [Theory]
    [MemberData(nameof(InvalidDrafts), DisableDiscoveryEnumeration = true)]
    public void Invalid_questions_get_one_clear_error(QuestionDraft draft) => Assert.Single(QuestionDraftValidator.Validate(draft));

    [Fact]
    public void Valid_questions_pass()
    {
        Assert.Empty(QuestionDraftValidator.Validate(Valid));
        Assert.Empty(QuestionDraftValidator.Validate(Valid with { ImageUrl = "https://example.com/a.png" }));
        Assert.Empty(QuestionDraftValidator.Validate(Valid with
        {
            Type = QuestionType.MultipleChoice,
            Options = [new("a", true), new("b", true)],
        }));
        Assert.Empty(QuestionDraftValidator.Validate(new QuestionDraft(QuestionType.Open, "Есе", 0, [])));
    }
}
