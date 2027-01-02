namespace OnlineExamer.Application.Users.Models;

public sealed record UserSummary(string Id, string UserName, string Email, bool IsAdmin);
