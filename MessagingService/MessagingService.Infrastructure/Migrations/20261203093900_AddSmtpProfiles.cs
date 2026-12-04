using MessagingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MessagingService.Infrastructure.Migrations;

[DbContext(typeof(MessagingDbContext))]
[Migration("20261203093900_AddSmtpProfiles")]
public partial class AddSmtpProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "TenancyId",
            schema: "dbo",
            table: "NotificationLogs",
            type: "bigint",
            nullable: true);


    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "TenancyId", schema: "dbo", table: "NotificationLogs");
    }
}
