namespace OnlineExamer.Domain;

public enum QuestionType
{
    /// <summary>One correct answer.</summary>
    SingleChoice = 0,

    /// <summary>Several correct answers. Points are given only for exactly the right set.</summary>
    MultipleChoice = 1,

    /// <summary>Answered in the student's own words. Shown, but never scored.</summary>
    Open = 2,

    /// <summary>A text that the next questions refer to. Shown, but not a question.</summary>
    ReadingText = 3,
}
