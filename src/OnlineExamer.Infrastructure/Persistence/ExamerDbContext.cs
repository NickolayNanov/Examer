using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Identity;

namespace OnlineExamer.Infrastructure.Persistence;

public class ExamerDbContext(DbContextOptions<ExamerDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IExamerDbContext
{
    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<Exam> Exams => Set<Exam>();

    public DbSet<Attempt> Attempts => Set<Attempt>();

    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    public DbSet<AttemptText> AttemptTexts => Set<AttemptText>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ExamerDbContext).Assembly);
    }
}

internal sealed class ExamerDbContextFactory(IDbContextFactory<ExamerDbContext> factory) : IExamerDbContextFactory
{
    public async Task<IExamerDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
        await factory.CreateDbContextAsync(cancellationToken);
}
