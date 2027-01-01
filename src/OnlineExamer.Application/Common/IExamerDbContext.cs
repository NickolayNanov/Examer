using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Common;

public interface IExamerDbContext : IAsyncDisposable
{
    DbSet<Subject> Subjects { get; }

    DbSet<Exam> Exams { get; }

    DbSet<Attempt> Attempts { get; }

    DbSet<AttemptAnswer> AttemptAnswers { get; }

    DbSet<AttemptText> AttemptTexts { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Creates a context for one operation. A Blazor connection can live for hours and run operations at the same time,
/// so it must not share one context.
/// </summary>
public interface IExamerDbContextFactory
{
    Task<IExamerDbContext> CreateAsync(CancellationToken cancellationToken = default);
}
