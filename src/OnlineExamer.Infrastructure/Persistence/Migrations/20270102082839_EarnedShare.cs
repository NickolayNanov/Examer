using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineExamer.Infrastructure.Persistence.Migrations;

/// <summary>Keeps the exact share of the points, because the rounded points can't tell it when a question changes.</summary>
public partial class EarnedShare : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<double>(
            name: "earned_share",
            table: "attempt_texts",
            type: "double precision",
            nullable: true);
        migrationBuilder.Sql("""
            UPDATE attempt_texts SET earned_share = attempt_texts.points::double precision / questions.points
            FROM questions
            WHERE questions.id = attempt_texts.question_id AND attempt_texts.points IS NOT NULL AND questions.points > 0;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "earned_share",
            table: "attempt_texts");
    }
}
