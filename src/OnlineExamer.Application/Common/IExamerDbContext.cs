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
