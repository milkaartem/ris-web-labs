using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class ExtractRolesAndAppealStatusesTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appeal_statuses",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    title = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appeal_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    title = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "appeal_statuses",
                columns: new[] { "id", "code", "title" },
                values: new object[,]
                {
                    { (short)1, "New", "Поступило" },
                    { (short)2, "InProgress", "В обработке" },
                    { (short)3, "Closed", "Исполнено" },
                    { (short)4, "Cancelled", "Отклонено" }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "code", "title" },
                values: new object[,]
                {
                    { (short)1, "Student", "Студент" },
                    { (short)2, "ViceDean", "Заместитель декана" },
                    { (short)3, "Staff", "Сотрудник деканата" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_appeal_statuses_code",
                table: "appeal_statuses",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roles_code",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.AddColumn<short>(
                name: "role_id",
                table: "users",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "status_id",
                table: "appeals",
                type: "smallint",
                nullable: true);

            migrationBuilder.Sql("UPDATE users u SET role_id = r.id FROM roles r WHERE r.code = u.role;");
            migrationBuilder.Sql("UPDATE appeals a SET status_id = s.id FROM appeal_statuses s WHERE s.code = a.status;");

            migrationBuilder.AlterColumn<short>(
                name: "role_id",
                table: "users",
                type: "smallint",
                nullable: false,
                defaultValue: (short)1,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "status_id",
                table: "appeals",
                type: "smallint",
                nullable: false,
                defaultValue: (short)1,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true);

            migrationBuilder.DropCheckConstraint(
                name: "CK_users_role",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "appeals_status_check",
                table: "appeals");

            migrationBuilder.DropIndex(
                name: "appeals_status_idx",
                table: "appeals");

            migrationBuilder.DropColumn(
                name: "role",
                table: "users");

            migrationBuilder.DropColumn(
                name: "status",
                table: "appeals");

            migrationBuilder.AlterColumn<short>(
                name: "role_id",
                table: "users",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldDefaultValue: (short)1);

            migrationBuilder.AlterColumn<short>(
                name: "status_id",
                table: "appeals",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldDefaultValue: (short)1);

            migrationBuilder.CreateIndex(
                name: "users_role_id_idx",
                table: "users",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "appeals_status_id_idx",
                table: "appeals",
                column: "status_id");

            migrationBuilder.AddForeignKey(
                name: "FK_appeals_appeal_statuses_status_id",
                table: "appeals",
                column: "status_id",
                principalTable: "appeal_statuses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_users_roles_role_id",
                table: "users",
                column: "role_id",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_appeals_appeal_statuses_status_id",
                table: "appeals");

            migrationBuilder.DropForeignKey(
                name: "FK_users_roles_role_id",
                table: "users");

            migrationBuilder.AddColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "appeals",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql("UPDATE users u SET role = r.code FROM roles r WHERE r.id = u.role_id;");
            migrationBuilder.Sql("UPDATE appeals a SET status = s.code FROM appeal_statuses s WHERE s.id = a.status_id;");

            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Student",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "appeals",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "New",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "users_role_id_idx",
                table: "users");

            migrationBuilder.DropIndex(
                name: "appeals_status_id_idx",
                table: "appeals");

            migrationBuilder.DropColumn(
                name: "role_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "status_id",
                table: "appeals");

            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldDefaultValue: "Student");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "appeals",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldDefaultValue: "New");

            migrationBuilder.CreateIndex(
                name: "appeals_status_idx",
                table: "appeals",
                column: "status");

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_role",
                table: "users",
                sql: "role IN ('Student', 'ViceDean', 'Staff')");

            migrationBuilder.AddCheckConstraint(
                name: "appeals_status_check",
                table: "appeals",
                sql: "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");

            migrationBuilder.DropTable(
                name: "appeal_statuses");

            migrationBuilder.DropTable(
                name: "roles");
        }
    }
}
