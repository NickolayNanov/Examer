using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineExamer.Infrastructure.Persistence.Migrations;

/// <summary>Lets a subject have several exams in a year, and prepares older databases for the exam files that are new.</summary>
public partial class ExamEditions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_exams_subject_id_year",
            table: "exams");

        migrationBuilder.AddColumn<string>(
            name: "edition",
            table: "exams",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "slug",
            table: "exams",
            type: "character varying(180)",
            maxLength: 180,
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql("UPDATE exams SET slug = year::text;");
        migrationBuilder.Sql(CorrectOldExams);

        // The files of today replace the twelve old exams, except where someone has solved one.
        migrationBuilder.Sql("""
            DELETE FROM exams USING subjects
            WHERE subjects.id = exams.subject_id AND subjects.slug IN ('balgarski-ezik', 'geografia') AND exams.year BETWEEN 2014 AND 2019
                AND NOT EXISTS (SELECT 1 FROM attempts WHERE attempts.exam_id = exams.id);
            """);

        migrationBuilder.CreateTable(
            name: "seeded_exams",
            columns: table => new
            {
                file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_seeded_exams", x => x.file_name);
            });

        migrationBuilder.CreateIndex(
            name: "ix_exams_subject_id_slug",
            table: "exams",
            columns: new[] { "subject_id", "slug" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "seeded_exams");

        migrationBuilder.DropIndex(
            name: "ix_exams_subject_id_slug",
            table: "exams");

        migrationBuilder.DropColumn(
            name: "edition",
            table: "exams");

        migrationBuilder.DropColumn(
            name: "slug",
            table: "exams");

        migrationBuilder.CreateIndex(
            name: "ix_exams_subject_id_year",
            table: "exams",
            columns: new[] { "subject_id", "year" },
            unique: true);
    }

    /// <summary>
    /// Two of the old Bulgarian exams disagreed with the official answers. "2019" had the questions of August with the
    /// answers of May, and "2016" had a wrong answer to its first question. Results that used them are counted again.
    /// </summary>
    private const string CorrectOldExams = """
        CREATE TEMPORARY TABLE corrected ON COMMIT DROP AS
        SELECT DISTINCT exams.id, exams.year
        FROM exams
        JOIN subjects ON subjects.id = exams.subject_id AND subjects.slug = 'balgarski-ezik'
        JOIN questions ON questions.exam_id = exams.id
        JOIN answer_options ON answer_options.question_id = questions.id
        WHERE (exams.year = 2019 AND answer_options.text LIKE '%живяхме, просяци%')
            OR (exams.year = 2016 AND answer_options.text LIKE '%неубясним%');

        WITH scored AS (
            SELECT questions.id, corrected.year, row_number() OVER (PARTITION BY corrected.id ORDER BY questions.number) AS place
            FROM questions
            JOIN corrected ON corrected.id = questions.exam_id
            WHERE EXISTS (SELECT 1 FROM answer_options WHERE question_id = questions.id)
        ), options AS (
            SELECT answer_options.id, scored.year, scored.place,
                row_number() OVER (PARTITION BY scored.id ORDER BY answer_options.position) AS choice
            FROM answer_options
            JOIN scored ON scored.id = answer_options.question_id
        )
        UPDATE answer_options SET is_correct = options.choice = CASE options.year
            WHEN 2016 THEN 2
            ELSE (ARRAY[1,1,2,3,4,4,4,2,4,4,4,2,4,4,2,3,2,4,3,4,1,4,2,3,1,2,4,1,1,3])[options.place]
        END
        FROM options
        WHERE options.id = answer_options.id AND (options.year = 2019 OR options.place = 1);

        UPDATE attempts SET score = (
            SELECT coalesce(sum(questions.points), 0)
            FROM attempt_answers
            JOIN questions ON questions.id = attempt_answers.question_id
            JOIN answer_options ON answer_options.id = attempt_answers.option_id
            WHERE attempt_answers.attempt_id = attempts.id AND answer_options.is_correct)
        WHERE submitted_at IS NOT NULL AND exam_id IN (SELECT id FROM corrected);

        UPDATE exams SET edition = 'август', slug = '2019-avgust'
        WHERE id IN (SELECT id FROM corrected WHERE year = 2019);
        """;
}
