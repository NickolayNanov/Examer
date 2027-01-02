using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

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
