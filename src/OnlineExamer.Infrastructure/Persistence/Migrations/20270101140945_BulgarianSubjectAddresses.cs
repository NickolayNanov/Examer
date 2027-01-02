using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineExamer.Infrastructure.Persistence.Migrations;

/// <summary>Subjects that a database already has get the addresses that new ones get from SlugGenerator.</summary>
public partial class BulgarianSubjectAddresses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        UPDATE subjects SET slug = renamed.new_slug
        FROM (VALUES
            ('biology', 'biologia'), ('history', 'istoria'), ('math', 'matematika'), ('geography', 'geografia'),
            ('english', 'angliyski-ezik'), ('bulgarian', 'balgarski-ezik'), ('psychology', 'psihologia')
        ) AS renamed (old_slug, new_slug)
        WHERE slug = renamed.old_slug;
        UPDATE subjects SET slug = regexp_replace(slug, 'iya(-|$)', 'ia\1', 'g') WHERE slug ~ 'iya(-|$)';
        """);

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The new addresses also work with the old version.
    }
}
