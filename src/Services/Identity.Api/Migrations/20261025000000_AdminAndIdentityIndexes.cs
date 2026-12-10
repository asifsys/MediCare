using Identity.Api.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Api.Migrations;

[DbContext(typeof(IdentityDbContext))]
[Migration("20261025000000_AdminAndIdentityIndexes")]
public partial class AdminAndIdentityIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Users_Roles_RoleId", table: "Users");
        migrationBuilder.AddForeignKey(name: "FK_Users_Roles_RoleId", table: "Users",
            column: "RoleId", principalTable: "Roles", principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AlterColumn<string>(
            name: "Email", table: "Users", type: "nvarchar(320)", maxLength: 320,
            nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");
        migrationBuilder.AlterColumn<string>(
            name: "FullName", table: "Users", type: "nvarchar(200)", maxLength: 200,
            nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");
        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash", table: "Users", type: "nvarchar(200)", maxLength: 200,
            nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");
        migrationBuilder.AlterColumn<string>(
            name: "Name", table: "Roles", type: "nvarchar(50)", maxLength: 50,
            nullable: false, oldClrType: typeof(string), oldType: "nvarchar(max)");
        migrationBuilder.AlterColumn<string>(
            name: "Description", table: "Roles", type: "nvarchar(300)", maxLength: 300,
            nullable: true, oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);

        migrationBuilder.CreateIndex(name: "IX_Users_Email", table: "Users", column: "Email", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Roles_Name", table: "Roles", column: "Name", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Users_Roles_RoleId", table: "Users");
        migrationBuilder.AddForeignKey(name: "FK_Users_Roles_RoleId", table: "Users",
            column: "RoleId", principalTable: "Roles", principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
        migrationBuilder.DropIndex(name: "IX_Users_Email", table: "Users");
        migrationBuilder.DropIndex(name: "IX_Roles_Name", table: "Roles");
        migrationBuilder.AlterColumn<string>(
            name: "Email", table: "Users", type: "nvarchar(max)", nullable: false,
            oldClrType: typeof(string), oldType: "nvarchar(320)", oldMaxLength: 320);
        migrationBuilder.AlterColumn<string>(
            name: "FullName", table: "Users", type: "nvarchar(max)", nullable: false,
            oldClrType: typeof(string), oldType: "nvarchar(200)", oldMaxLength: 200);
        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash", table: "Users", type: "nvarchar(max)", nullable: false,
            oldClrType: typeof(string), oldType: "nvarchar(200)", oldMaxLength: 200);
        migrationBuilder.AlterColumn<string>(
            name: "Name", table: "Roles", type: "nvarchar(max)", nullable: false,
            oldClrType: typeof(string), oldType: "nvarchar(50)", oldMaxLength: 50);
        migrationBuilder.AlterColumn<string>(
            name: "Description", table: "Roles", type: "nvarchar(max)", nullable: true,
            oldClrType: typeof(string), oldType: "nvarchar(300)", oldMaxLength: 300, oldNullable: true);
    }
}
