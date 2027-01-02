using OnlineExamer.Domain;

namespace OnlineExamer.UnitTests;

public class AnswerKeyTests
{
    [Theory]
    [InlineData("Дунав", "дунав", true)]
    [InlineData("Дунав", " „Дунав“. ", true)]
    [InlineData("Дунав", "Дунаф", false)]
    [InlineData("Дунав", "", false)]
    [InlineData("народни танци | танци", "Танци", true)]
    [InlineData("няма да", "нямада", false)]
    [InlineData("А", "A", true)] // Cyrillic and Latin
    [InlineData("3,5", "3.5", true)]
    [InlineData("3,5", "35", false)]
    [InlineData("−7", "- 7", true)]
    [InlineData("195", "x = 195", true)]
    [InlineData("24 cm²", "24cm2", true)]
    [InlineData("24 cm²", "24 см²", true)]
    [InlineData("1396 г.", "1396", true)]
    [InlineData("С₅Н₈", "C5H8", true)]
    [InlineData("1/2", "1", false)]
    [InlineData("The boy asked if/whether he could go.", "the boy asked whether he could go", true)]
    [InlineData("The boy asked if/whether he could go.", "the boy asked that he could go", false)]
    [InlineData("Sally came second (in the competition)", "Sally came second", true)]
    [InlineData("Sally came second (in the competition)", "Sally came second in the competition", true)]
    [InlineData("2", "(2)", true)]
    [InlineData("2 (4) (5) (1)", "2", false)] // All four numbers are needed.
    [InlineData("2 (4) (5) (1)", "2 (4) (5) (1)", true)]
    [InlineData("v = k.c(CO).c(H2O)", "v = k.c.c", false)]
    [InlineData("v = k.c(CO).c(H2O)", "V=k.c(CO).c(H₂O)", true)]
    [InlineData("SUM()", "sum", true)]
    [InlineData("You haven’t", "You haven't", true)]
    public void One_answer_is_compared_without_differences_that_do_not_matter(string key, string answer, bool isRight) =>
        Assert.Equal(isRight ? 2 : 0, AnswerKey.Parse(key).Score([answer], 2));

    [Theory]
    [InlineData("1 ; 3 ; 4", "4, 1 и 3", 3)]
    [InlineData("1 ; 3 ; 4", "1 3 4", 3)]
    [InlineData("1 ; 3 ; 4", "1;3", 2)]
    [InlineData("1 ; 3 ; 4", "1, 1, 1", 1)]
    [InlineData("1 ; 3 ; 4", "1, 2, 3, 4, 5", 0)]
    [InlineData("килийно ; XVI век | 16 век", "16 век, килийно", 3)]
    [InlineData("a | b | c ; a | b ; a", "a; b; c", 3)] // Each fits another item, in any order.
    [InlineData("a | b | c ; a | b ; a", "c; b; a", 3)]
    [InlineData("a | b ; a ; c", "b; b; c", 2)]
    [InlineData("2 > 1 > 3", "2, 1, 3", 3)]
    [InlineData("2 > 1 > 3", "1, 2, 3", 0)]
    [InlineData("1 ; 2 ; 3 ; 4 ; 5 ; 6", "1", 1)] // Half a point goes up.
    public void Several_answers_share_the_points(string key, string answer, int points) =>
        Assert.Equal(points, AnswerKey.Parse(key).Score([answer], 3));

    [Fact]
    public void Each_part_has_its_own_label_and_points()
    {
        var key = AnswerKey.Parse("А) 2 ; 4\nБ) Дунав");

        Assert.Equal(["А", "Б"], key.Parts.Select(part => part.Label));
        Assert.Equal(6, key.Score(["2,4", "Дунав"], 6));
        Assert.Equal(4, key.Score(["2,4", "Марица"], 6));
        Assert.Equal(2, key.Score(["", "Дунав"], 6));
        Assert.Equal("А) 2; 4\nБ) Дунав", key.Describe());
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("А)\nБ)", 2)]
    [InlineData("А) 1\nБ)", 2)]
    public void Without_all_the_accepted_answers_a_person_has_to_check(string? text, int parts)
    {
        var key = AnswerKey.Parse(text);

        Assert.False(key.CanCheck);
        Assert.Equal(parts, key.Parts.Count);
        Assert.Throws<InvalidOperationException>(() => key.Score(["1"], 1));
    }
}
