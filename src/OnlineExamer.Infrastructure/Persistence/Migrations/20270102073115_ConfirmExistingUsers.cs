using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineExamer.Infrastructure.Persistence.Migrations;

/// <summary>Accounts from before the site asked for a confirmed email could not sign in anymore.</summary>
public partial class ConfirmExistingUsers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""UPDATE "AspNetUsers" SET email_confirmed = TRUE""");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
