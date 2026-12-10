using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Patient.Api.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            //migrationBuilder.CreateTable(
            //    name: "Patients",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            //        LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            //        Dob = table.Column<DateOnly>(type: "date", nullable: false),
            //        Gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            //        BloodGroup = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
            //        Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
            //        Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
            //        EmergencyContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
            //        EmergencyContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
            //        InsuranceProvider = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
            //        InsuranceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            //        CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_Patients", x => x.Id);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "Allergies",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        Allergen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            //        Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            //        Reaction = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
            //        CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_Allergies", x => x.Id);
            //        table.ForeignKey(
            //            name: "FK_Allergies_Patients_PatientId",
            //            column: x => x.PatientId,
            //            principalTable: "Patients",
            //            principalColumn: "Id",
            //            onDelete: ReferentialAction.Cascade);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "MedicalHistories",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        Condition = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            //        DiagnosedOn = table.Column<DateOnly>(type: "date", nullable: true),
            //        Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            //        CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_MedicalHistories", x => x.Id);
            //        table.ForeignKey(
            //            name: "FK_MedicalHistories_Patients_PatientId",
            //            column: x => x.PatientId,
            //            principalTable: "Patients",
            //            principalColumn: "Id",
            //            onDelete: ReferentialAction.Cascade);
            //    });

            //migrationBuilder.CreateIndex(
            //    name: "IX_Allergies_PatientId",
            //    table: "Allergies",
            //    column: "PatientId");

            //migrationBuilder.CreateIndex(
            //    name: "IX_MedicalHistories_PatientId",
            //    table: "MedicalHistories",
            //    column: "PatientId");

            //migrationBuilder.CreateIndex(
            //    name: "IX_Patients_UserId",
            //    table: "Patients",
            //    column: "UserId",
            //    unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Allergies");

            migrationBuilder.DropTable(
                name: "MedicalHistories");

            migrationBuilder.DropTable(
                name: "Patients");
        }
    }
}
