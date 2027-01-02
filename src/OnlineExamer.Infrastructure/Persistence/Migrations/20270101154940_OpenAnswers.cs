using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineExamer.Infrastructure.Persistence.Migrations;

/// <summary>Lets students answer open questions, and the app follow which exam came from which file.</summary>
public partial class OpenAnswers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "content_hash",
            table: "seeded_exams",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "exam_id",
            table: "seeded_exams",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "answer_key",
            table: "questions",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "solution",
            table: "questions",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "solution_image_url",
            table: "questions",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "attempt_texts",
            columns: table => new
            {
                attempt_id = table.Column<int>(type: "integer", nullable: false),
                question_id = table.Column<int>(type: "integer", nullable: false),
                parts = table.Column<List<string>>(type: "text[]", nullable: false),
                points = table.Column<int>(type: "integer", nullable: true),
                is_self_assessed = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_attempt_texts", x => new { x.attempt_id, x.question_id });
                table.ForeignKey(
                    name: "fk_attempt_texts_attempts_attempt_id",
                    column: x => x.attempt_id,
                    principalTable: "attempts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_attempt_texts_question_question_id",
                    column: x => x.question_id,
                    principalTable: "questions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_seeded_exams_exam_id",
            table: "seeded_exams",
            column: "exam_id");

        migrationBuilder.CreateIndex(
            name: "ix_attempt_texts_question_id",
            table: "attempt_texts",
            column: "question_id");

        migrationBuilder.AddForeignKey(
            name: "fk_seeded_exams_exams_exam_id",
            table: "seeded_exams",
            column: "exam_id",
            principalTable: "exams",
            principalColumn: "id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_seeded_exams_exams_exam_id",
            table: "seeded_exams");

        migrationBuilder.DropTable(
            name: "attempt_texts");

        migrationBuilder.DropIndex(
            name: "ix_seeded_exams_exam_id",
            table: "seeded_exams");

        migrationBuilder.DropColumn(
            name: "content_hash",
            table: "seeded_exams");

        migrationBuilder.DropColumn(
            name: "exam_id",
            table: "seeded_exams");

        migrationBuilder.DropColumn(
            name: "answer_key",
            table: "questions");

        migrationBuilder.DropColumn(
            name: "solution",
            table: "questions");

        migrationBuilder.DropColumn(
            name: "solution_image_url",
            table: "questions");
    }
}
