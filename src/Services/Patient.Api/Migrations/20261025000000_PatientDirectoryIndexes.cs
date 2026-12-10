using Patient.Api.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Patient.Api.Migrations;

[DbContext(typeof(PatientDbContext))]
[Migration("20261025000000_PatientDirectoryIndexes")]
public partial class PatientDirectoryIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(name: "IX_Patients_CreatedAt", table: "Patients", column: "CreatedAt");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Patients_CreatedAt", table: "Patients");
    }
}
