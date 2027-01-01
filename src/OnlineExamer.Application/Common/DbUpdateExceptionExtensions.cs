using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace OnlineExamer.Application.Common;

public static class DbUpdateExceptionExtensions
{
    /// <summary>The SQL standard code for a broken unique rule.</summary>
    private const string UniqueViolation = "23505";

    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is DbException { SqlState: UniqueViolation };
}
