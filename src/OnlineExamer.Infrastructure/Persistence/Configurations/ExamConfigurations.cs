using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Seeding;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

internal sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.Property(subject => subject.Name).HasMaxLength(Subject.NameMaxLength);
        builder.Property(subject => subject.Slug).HasMaxLength(Subject.NameMaxLength * 3);
        builder.HasIndex(subject => subject.Name).IsUnique();
        builder.HasIndex(subject => subject.Slug).IsUnique();
    }
}

internal sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.Ignore(exam => exam.MaxScore);
        builder.Property(exam => exam.Edition).HasMaxLength(Exam.EditionMaxLength);
        builder.Property(exam => exam.Slug).HasMaxLength(Exam.EditionMaxLength * 3);
        builder.HasIndex(exam => new { exam.SubjectId, exam.Slug }).IsUnique();
        builder.HasOne(exam => exam.Subject).WithMany(subject => subject.Exams).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SeededExamConfiguration : IEntityTypeConfiguration<SeededExam>
{
    public void Configure(EntityTypeBuilder<SeededExam> builder)
    {
        builder.ToTable("seeded_exams");
        builder.HasKey(seeded => seeded.FileName);
        builder.Property(seeded => seeded.FileName).HasMaxLength(200);
        builder.Property(seeded => seeded.ContentHash).HasMaxLength(64);
        builder.HasOne<Exam>().WithMany().HasForeignKey(seeded => seeded.ExamId).OnDelete(DeleteBehavior.SetNull);
    }
}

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

internal sealed class AnswerOptionConfiguration : IEntityTypeConfiguration<AnswerOption>
{
    public void Configure(EntityTypeBuilder<AnswerOption> builder)
    {
        builder.ToTable("answer_options");
        builder.HasIndex(option => new { option.QuestionId, option.Position }).IsUnique();
        builder.HasOne<Question>().WithMany(question => question.Options).HasForeignKey(option => option.QuestionId);
    }
}
