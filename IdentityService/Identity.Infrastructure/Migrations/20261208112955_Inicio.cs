using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261208112955_Inicio : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "dbo");

        migrationBuilder.CreateTable(
            name: "Tenancy",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Ativo = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                RazaoSocial = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Fantasia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Cnpj = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: false),
                TipoTenancy = table.Column<int>(type: "int", nullable: false),
                Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Celular = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                Telefone = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                SmtpHost = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SmtpPort = table.Column<int>(type: "int", nullable: false),
                SmtpPassword = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                SmtpEnableSsl = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                Cep = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                Uf = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Cidade = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Endereco = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Bairro = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Complemento = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                DataInclusao = table.Column<DateTime>(type: "datetime2", nullable: false),
                DataAlteracao = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tenancy", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AuthUsers",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                Ativo = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                TenancyAtiva = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                PrimeiroAcesso = table.Column<bool>(type: "bit", nullable: false),
                TokenVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Role = table.Column<int>(type: "int", nullable: false),
                DataInclusao = table.Column<DateTime>(type: "datetime2", nullable: false),
                DataAlteracao = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuthUsers", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuthUsers_Tenancy_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "Tenancy",
                    principalColumn: "Id");
            });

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
                table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_OutboxMessages_Tenancy_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "Tenancy",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                AuthUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReplacedByTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_AuthUsers_AuthUserId",
                    column: x => x.AuthUserId,
                    principalSchema: "dbo",
                    principalTable: "AuthUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuthUsers_PrimeiroAcesso",
            schema: "dbo",
            table: "AuthUsers",
            column: "PrimeiroAcesso");

        migrationBuilder.CreateIndex(
            name: "IX_AuthUsers_TenancyId",
            schema: "dbo",
            table: "AuthUsers",
            column: "TenancyId");

        migrationBuilder.CreateIndex(
            name: "IX_AuthUsers_UserName",
            schema: "dbo",
            table: "AuthUsers",
            column: "UserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_ProcessedAtUtc_NextAttemptAtUtc_CreatedAtUtc",
            schema: "dbo",
            table: "OutboxMessages",
            columns: new[] { "ProcessedAtUtc", "NextAttemptAtUtc", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_TenancyId",
            schema: "dbo",
            table: "OutboxMessages",
            column: "TenancyId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_AuthUserId",
            schema: "dbo",
            table: "RefreshTokens",
            column: "AuthUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_FamilyId",
            schema: "dbo",
            table: "RefreshTokens",
            column: "FamilyId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            schema: "dbo",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OutboxMessages",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "RefreshTokens",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "AuthUsers",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "Tenancy",
            schema: "dbo");
    }
}
