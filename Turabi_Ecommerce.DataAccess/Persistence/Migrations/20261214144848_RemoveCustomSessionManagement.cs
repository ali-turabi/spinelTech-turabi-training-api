using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Turabi_Ecommerce.DataAccess.Persistence.Migrations;

public partial class RemoveCustomSessionManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DECLARE @now datetime2 = SYSUTCDATETIME();

            UPDATE token
            SET [RevokedAt] = @now, [UpdatedAt] = @now, [UpdatedBy] = NULL
            FROM [dbo].[RefreshTokens] AS token
            LEFT JOIN [dbo].[UserSessions] AS legacy ON legacy.[Id] = token.[SessionId]
            WHERE token.[RevokedAt] IS NULL
              AND (legacy.[Id] IS NULL OR legacy.[IsDeleted] = 1
                   OR legacy.[RevokedAt] IS NOT NULL OR legacy.[UserId] <> token.[UserId]);
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_RefreshTokens_UserSessions_SessionId",
            table: "RefreshTokens");

        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_SessionId",
            table: "RefreshTokens");

        migrationBuilder.DropColumn(
            name: "SessionId",
            table: "RefreshTokens");

        migrationBuilder.DropTable(name: "UserSessions");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("The removed device and login records cannot be reconstructed.");
}
