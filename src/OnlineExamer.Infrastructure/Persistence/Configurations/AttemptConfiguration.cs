using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Identity;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

internal sealed class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(attempt => attempt.UserId);
        builder.HasOne(attempt => attempt.Exam).WithMany(exam => exam.Attempts).HasForeignKey(attempt => attempt.ExamId);
        builder.HasIndex(attempt => new { attempt.UserId, attempt.SubmittedAt });

        // A student has at most one open attempt at an exam.
        builder.HasIndex(attempt => new { attempt.UserId, attempt.ExamId }).IsUnique().HasFilter("submitted_at IS NULL");
    }
}
