using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

internal sealed class AttemptTextConfiguration : IEntityTypeConfiguration<AttemptText>
{
    public void Configure(EntityTypeBuilder<AttemptText> builder)
    {
        builder.HasKey(text => new { text.AttemptId, text.QuestionId });
        builder.HasOne<Attempt>().WithMany(attempt => attempt.Texts).HasForeignKey(text => text.AttemptId);
        builder.HasOne<Question>().WithMany().HasForeignKey(text => text.QuestionId);
    }
}
