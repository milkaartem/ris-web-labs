using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class OptimizeDbIndexesAndPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_appeals_created_by_user_id",
                table: "appeals",
                newName: "appeals_created_by_user_id_idx");

            migrationBuilder.RenameIndex(
                name: "IX_appeals_assignee_user_id",
                table: "appeals",
                newName: "appeals_assignee_user_id_idx");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.Sql("CREATE UNIQUE INDEX users_email_lower_idx ON users (lower(email));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS users_email_lower_idx;");

            migrationBuilder.RenameIndex(
                name: "appeals_created_by_user_id_idx",
                table: "appeals",
                newName: "IX_appeals_created_by_user_id");

            migrationBuilder.RenameIndex(
                name: "appeals_assignee_user_id_idx",
                table: "appeals",
                newName: "IX_appeals_assignee_user_id");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);
        }
    }
}
