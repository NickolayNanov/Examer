using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("questions");
        builder.Ignore(question => question.IsChoice);
        builder.Ignore(question => question.IsText);
        builder.Property(question => question.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(question => question.ImageUrl).HasMaxLength(Question.ImageUrlMaxLength);
        builder.Property(question => question.SolutionImageUrl).HasMaxLength(Question.ImageUrlMaxLength);
        builder.HasIndex(question => new { question.ExamId, question.Number }).IsUnique();
        builder.HasOne<Exam>().WithMany(exam => exam.Questions).HasForeignKey(question => question.ExamId);
    }
}
