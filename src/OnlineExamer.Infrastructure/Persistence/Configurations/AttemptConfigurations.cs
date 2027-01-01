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

internal sealed class AttemptTextConfiguration : IEntityTypeConfiguration<AttemptText>
{
    public void Configure(EntityTypeBuilder<AttemptText> builder)
    {
        builder.HasKey(text => new { text.AttemptId, text.QuestionId });
        builder.HasOne<Attempt>().WithMany(attempt => attempt.Texts).HasForeignKey(text => text.AttemptId);
        builder.HasOne<Question>().WithMany().HasForeignKey(text => text.QuestionId);
    }
}

internal sealed class AttemptAnswerConfiguration : IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AttemptAnswer> builder)
    {
        builder.HasKey(answer => new { answer.AttemptId, answer.OptionId });
        builder.HasOne<Attempt>().WithMany(attempt => attempt.Answers).HasForeignKey(answer => answer.AttemptId);
        builder.HasOne<Question>().WithMany().HasForeignKey(answer => answer.QuestionId);
        builder.HasOne<AnswerOption>().WithMany().HasForeignKey(answer => answer.OptionId);
    }
}
