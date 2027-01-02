using Microsoft.AspNetCore.Identity;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Infrastructure.Identity;

internal static class IdentityResultExtensions
{
    public static Result ToResult(this IdentityResult result) =>
        result.Succeeded ? Result.Success : Result.Failure(string.Join(" ", result.Errors.Select(error => error.Description)));
}
