using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Doctor.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            //migrationBuilder.CreateTable(
            //    name: "Doctors",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            //        LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            //        LicenseNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
            //        Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            //        ConsultationFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
            //        YearsExperience = table.Column<int>(type: "int", nullable: false),
            //        IsVerified = table.Column<bool>(type: "bit", nullable: false),
            //        Rating = table.Column<double>(type: "float", nullable: false),
            //        CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_Doctors", x => x.Id);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "Specialties",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            //        Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_Specialties", x => x.Id);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "TimeOffs",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        StartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        EndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_TimeOffs", x => x.Id);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "AvailabilitySlots",
            //    columns: table => new
            //    {
            //        Id = table.Column<int>(type: "int", nullable: false),
            //        DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        DayOfWeek = table.Column<int>(type: "int", nullable: false),
            //        StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
            //        EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
            //        SlotMinutes = table.Column<int>(type: "int", nullable: false),
            //        IsActive = table.Column<bool>(type: "bit", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_AvailabilitySlots", x => x.Id);
            //        table.ForeignKey(
            //            name: "FK_AvailabilitySlots_Doctors_DoctorId",
            //            column: x => x.DoctorId,
            //            principalTable: "Doctors",
            //            principalColumn: "Id",
            //            onDelete: ReferentialAction.Cascade);
            //    });

            //migrationBuilder.CreateTable(
            //    name: "DoctorSpecialties",
            //    columns: table => new
            //    {
            //        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        SpecialtyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_DoctorSpecialties", x => x.Id);
            //        table.ForeignKey(
            //            name: "FK_DoctorSpecialties_Doctors_DoctorId",
            //            column: x => x.DoctorId,
            //            principalTable: "Doctors",
            //            principalColumn: "Id",
            //            onDelete: ReferentialAction.Cascade);
            //        table.ForeignKey(
            //            name: "FK_DoctorSpecialties_Specialties_SpecialtyId",
            //            column: x => x.SpecialtyId,
            //            principalTable: "Specialties",
            //            principalColumn: "Id",
            //            onDelete: ReferentialAction.Cascade);
            //    });

            //migrationBuilder.CreateIndex(
            //    name: "IX_AvailabilitySlots_DoctorId_DayOfWeek_IsActive",
            //    table: "AvailabilitySlots",
            //    columns: new[] { "DoctorId", "DayOfWeek", "IsActive" });

            //migrationBuilder.CreateIndex(
            //    name: "IX_Doctors_ConsultationFee",
            //    table: "Doctors",
            //    column: "ConsultationFee");

            //migrationBuilder.CreateIndex(
            //    name: "IX_Doctors_IsVerified_Rating",
            //    table: "Doctors",
            //    columns: new[] { "IsVerified", "Rating" });

            //migrationBuilder.CreateIndex(
            //    name: "IX_Doctors_LicenseNumber",
            //    table: "Doctors",
            //    column: "LicenseNumber",
            //    unique: true);

            //migrationBuilder.CreateIndex(
            //    name: "IX_Doctors_UserId",
            //    table: "Doctors",
            //    column: "UserId",
            //    unique: true);

            //migrationBuilder.CreateIndex(
            //    name: "IX_DoctorSpecialties_DoctorId_SpecialtyId",
            //    table: "DoctorSpecialties",
            //    columns: new[] { "DoctorId", "SpecialtyId" },
            //    unique: true);

            //migrationBuilder.CreateIndex(
            //    name: "IX_DoctorSpecialties_SpecialtyId",
            //    table: "DoctorSpecialties",
            //    column: "SpecialtyId");

            //migrationBuilder.CreateIndex(
            //    name: "IX_Specialties_Code",
            //    table: "Specialties",
            //    column: "Code",
            //    unique: true);

            //migrationBuilder.CreateIndex(
            //    name: "IX_TimeOffs_DoctorId_StartUtc",
            //    table: "TimeOffs",
            //    columns: new[] { "DoctorId", "StartUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AvailabilitySlots");

            migrationBuilder.DropTable(
                name: "DoctorSpecialties");

            migrationBuilder.DropTable(
                name: "TimeOffs");

            migrationBuilder.DropTable(
                name: "Doctors");

            migrationBuilder.DropTable(
                name: "Specialties");
        }
    }
}
