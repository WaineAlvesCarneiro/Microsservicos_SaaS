using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261204100000_AddOutboxAndTenancySmtp")]
public partial class AddOutboxAndTenancySmtp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(name: "Host", schema: "dbo", table: "Tenancy", newName: "SmtpHost");
        migrationBuilder.RenameColumn(name: "Porta", schema: "dbo", table: "Tenancy", newName: "SmtpPort");
        migrationBuilder.RenameColumn(name: "Senha", schema: "dbo", table: "Tenancy", newName: "SmtpPassword");
        migrationBuilder.AlterColumn<string>(
            name: "SmtpPassword", schema: "dbo", table: "Tenancy",
            type: "nvarchar(2048)", maxLength: 2048, nullable: true,
            oldClrType: typeof(string), oldType: "nvarchar(255)", oldMaxLength: 255, oldNullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "SmtpEnableSsl", schema: "dbo", table: "Tenancy",
            type: "bit", nullable: false, defaultValue: true);
        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MessageType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                AttemptCount = table.Column<int>(type: "int", nullable: false),
                LastErrorType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                LeaseToken = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: true),
                LeaseUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                TenancyId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMessages", message => message.Id);
                table.ForeignKey(
                    name: "FK_OutboxMessages_Tenancy_TenancyId",
                    column: message => message.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "Tenancy",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_TenancyId", schema: "dbo", table: "OutboxMessages", column: "TenancyId");
        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_ProcessedAtUtc_NextAttemptAtUtc_CreatedAtUtc",
            schema: "dbo", table: "OutboxMessages",
            columns: new[] { "ProcessedAtUtc", "NextAttemptAtUtc", "CreatedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "OutboxMessages", schema: "dbo");
        migrationBuilder.RenameColumn(name: "SmtpHost", schema: "dbo", table: "Tenancy", newName: "Host");
        migrationBuilder.RenameColumn(name: "SmtpPort", schema: "dbo", table: "Tenancy", newName: "Porta");
        migrationBuilder.AlterColumn<string>(
            name: "SmtpPassword", schema: "dbo", table: "Tenancy",
            type: "nvarchar(255)", maxLength: 255, nullable: true,
            oldClrType: typeof(string), oldType: "nvarchar(2048)", oldMaxLength: 2048, oldNullable: true);
        migrationBuilder.RenameColumn(name: "SmtpPassword", schema: "dbo", table: "Tenancy", newName: "Senha");
        migrationBuilder.DropColumn(name: "SmtpEnableSsl", schema: "dbo", table: "Tenancy");
    }
}
