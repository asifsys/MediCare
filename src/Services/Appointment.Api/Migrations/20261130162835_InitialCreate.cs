using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Appointment.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Appointments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppointmentNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientFullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorNameSnapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ScheduledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ConsultationFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Appointments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OccurredOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppOutboxMessages", x => x.Id);
                });

            //migrationBuilder.CreateTable(
            //    name: "InboxState",
            //    columns: table => new
            //    {
            //        Id = table.Column<long>(type: "bigint", nullable: false)
            //            .Annotation("SqlServer:Identity", "1, 1"),
            //        MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        ConsumerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        LockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
            //        Received = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        ReceiveCount = table.Column<int>(type: "int", nullable: false),
            //        ExpirationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
            //        Consumed = table.Column<DateTime>(type: "datetime2", nullable: true),
            //        Delivered = table.Column<DateTime>(type: "datetime2", nullable: true),
            //        LastSequenceNumber = table.Column<long>(type: "bigint", nullable: true)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_InboxState", x => x.Id);
            //        table.UniqueConstraint("AK_InboxState_MessageId_ConsumerId", x => new { x.MessageId, x.ConsumerId });
            //    });

            //migrationBuilder.CreateTable(
            //    name: "OutboxState",
            //    columns: table => new
            //    {
            //        OutboxId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        LockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
            //        Created = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        Delivered = table.Column<DateTime>(type: "datetime2", nullable: true),
            //        LastSequenceNumber = table.Column<long>(type: "bigint", nullable: true)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_OutboxState", x => x.OutboxId);
            //    });

            migrationBuilder.CreateTable(
                name: "AppointmentStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: true),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppointmentStatusHistory_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            //migrationBuilder.CreateTable(
            //    name: "OutboxMessage",
            //    columns: table => new
            //    {
            //        SequenceNumber = table.Column<long>(type: "bigint", nullable: false)
            //            .Annotation("SqlServer:Identity", "1, 1"),
            //        EnqueueTime = table.Column<DateTime>(type: "datetime2", nullable: true),
            //        SentTime = table.Column<DateTime>(type: "datetime2", nullable: false),
            //        Headers = table.Column<string>(type: "nvarchar(max)", nullable: true),
            //        Properties = table.Column<string>(type: "nvarchar(max)", nullable: true),
            //        InboxMessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        InboxConsumerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        OutboxId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            //        ContentType = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
            //        MessageType = table.Column<string>(type: "nvarchar(max)", nullable: false),
            //        Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
            //        ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        InitiatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            //        SourceAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
            //        DestinationAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
            //        ResponseAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
            //        FaultAddress = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
            //        ExpirationTime = table.Column<DateTime>(type: "datetime2", nullable: true)
            //    },
            //    constraints: table =>
            //    {
            //        table.PrimaryKey("PK_OutboxMessage", x => x.SequenceNumber);
            //        table.ForeignKey(
            //            name: "FK_OutboxMessage_InboxState_InboxMessageId_InboxConsumerId",
            //            columns: x => new { x.InboxMessageId, x.InboxConsumerId },
            //            principalTable: "InboxState",
            //            principalColumns: new[] { "MessageId", "ConsumerId" });
            //        table.ForeignKey(
            //            name: "FK_OutboxMessage_OutboxState_OutboxId",
            //            column: x => x.OutboxId,
            //            principalTable: "OutboxState",
            //            principalColumn: "OutboxId");
            //    });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_AppointmentNo",
                table: "Appointments",
                column: "AppointmentNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId_ScheduledAtUtc",
                table: "Appointments",
                columns: new[] { "DoctorId", "ScheduledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PatientId_ScheduledAtUtc",
                table: "Appointments",
                columns: new[] { "PatientId", "ScheduledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Status",
                table: "Appointments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentStatusHistory_AppointmentId",
                table: "AppointmentStatusHistory",
                column: "AppointmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AppOutboxMessages_ProcessedOn",
                table: "AppOutboxMessages",
                column: "ProcessedOn");

            //migrationBuilder.CreateIndex(
            //    name: "IX_InboxState_Delivered",
            //    table: "InboxState",
            //    column: "Delivered");

            //migrationBuilder.CreateIndex(
            //    name: "IX_OutboxMessage_EnqueueTime",
            //    table: "OutboxMessage",
            //    column: "EnqueueTime");

            //migrationBuilder.CreateIndex(
            //    name: "IX_OutboxMessage_ExpirationTime",
            //    table: "OutboxMessage",
            //    column: "ExpirationTime");

            //migrationBuilder.CreateIndex(
            //    name: "IX_OutboxMessage_InboxMessageId_InboxConsumerId_SequenceNumber",
            //    table: "OutboxMessage",
            //    columns: new[] { "InboxMessageId", "InboxConsumerId", "SequenceNumber" },
            //    unique: true,
            //    filter: "[InboxMessageId] IS NOT NULL AND [InboxConsumerId] IS NOT NULL");

            //migrationBuilder.CreateIndex(
            //    name: "IX_OutboxMessage_OutboxId_SequenceNumber",
            //    table: "OutboxMessage",
            //    columns: new[] { "OutboxId", "SequenceNumber" },
            //    unique: true,
            //    filter: "[OutboxId] IS NOT NULL");

            //migrationBuilder.CreateIndex(
            //    name: "IX_OutboxState_Created",
            //    table: "OutboxState",
            //    column: "Created");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentStatusHistory");

            migrationBuilder.DropTable(
                name: "AppOutboxMessages");

            migrationBuilder.DropTable(
                name: "OutboxMessage");

            migrationBuilder.DropTable(
                name: "Appointments");

            migrationBuilder.DropTable(
                name: "InboxState");

            migrationBuilder.DropTable(
                name: "OutboxState");
        }
    }
}
