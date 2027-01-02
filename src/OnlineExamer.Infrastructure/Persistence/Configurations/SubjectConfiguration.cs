using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineExamer.Domain;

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
