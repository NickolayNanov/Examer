namespace OnlineExamer.Application.Common;

/// <summary>The outcome of an operation. The error is a message for the user.</summary>
public record Result(string? Error)
{
    public bool Succeeded => Error is null;

    public static Result Success { get; } = new((string?)null);

    public static Result Failure(string error) => new(error);
}
