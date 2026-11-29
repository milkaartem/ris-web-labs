using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "password_hash",
                table: "users",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "id",
                keyValue: 1,
                column: "password_hash",
                value: "AQAAAAIAAYagAAAAENSesmpgVrTtigB3B7gL2zrDqUy9wrXW8H+dxh1LaRJX/mIR9tVRFncJa/Yi6lY4tg==");

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "id",
                keyValue: 2,
                column: "password_hash",
                value: "AQAAAAIAAYagAAAAEPymA5V1Lt6kxKYIYxeOKVpnuN+Ddtb7h8vXdZReYnR0OcIDqrydR4cQtzCivkYLIw==");

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "id",
                keyValue: 3,
                column: "password_hash",
                value: "AQAAAAIAAYagAAAAEGs/NxcRE6P3v1EUxuVCDx3qhzIh0hA5BtNetORjuk2q96UPfA1cLLi+cFI04v2mKA==");

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "id",
                keyValue: 4,
                column: "password_hash",
                value: "AQAAAAIAAYagAAAAEPEITn+GjIej7tNAdzzIWER4+kfAdvqHIiveghVO3+FuwiqqBoQhaA98fFdd2rz00Q==");

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "id", "created_at", "email", "full_name", "password_hash", "role" },
                values: new object[] { 5, new DateTime(2026, 9, 1, 0, 0, 0, 0, DateTimeKind.Utc), "petrov.da@kgeu.ru", "Петров Дмитрий Алексеевич", "AQAAAAIAAYagAAAAEDrHJNJxfaHH0kE8zipfig0ivhN6YbTiisMdNyzsbIofG6YUpyVa/EKGWkdRFrd/MQ==", "Staff" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "users",
                keyColumn: "id",
                keyValue: 5);

            migrationBuilder.DropColumn(
                name: "password_hash",
                table: "users");
        }
    }
}
