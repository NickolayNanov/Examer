using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Seeding;

namespace OnlineExamer.Infrastructure.Persistence.Configurations;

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
