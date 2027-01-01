namespace OnlineExamer.Application.Attempts.Models;

/// <summary>A place to write in, for one part of an open question.</summary>
/// <param name="IsShort">The site checks it, so the answer is a few words.</param>
/// <param name="IsList">Several answers are expected.</param>
public sealed record TextBox(string Label, string Text, bool IsShort, bool IsList);
