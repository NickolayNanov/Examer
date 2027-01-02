using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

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
