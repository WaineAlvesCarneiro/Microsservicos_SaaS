using MessagingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MessagingService.Infrastructure.Migrations;

[DbContext(typeof(MessagingDbContext))]
[Migration("20261204101000_RemoveLocalSmtpProfiles")]
public partial class RemoveLocalSmtpProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF OBJECT_ID(N'[dbo].[SmtpProfiles]', N'U') IS NOT NULL DROP TABLE [dbo].[SmtpProfiles];");
        migrationBuilder.Sql("IF COL_LENGTH(N'dbo.NotificationLogs', N'TenancyId') IS NULL ALTER TABLE [dbo].[NotificationLogs] ADD [TenancyId] bigint NULL;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF COL_LENGTH(N'dbo.NotificationLogs', N'TenancyId') IS NOT NULL ALTER TABLE [dbo].[NotificationLogs] DROP COLUMN [TenancyId];");
    }
}
