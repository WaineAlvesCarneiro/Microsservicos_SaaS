using Identity.Application.Mappings;
using Identity.Application.Options;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Interfaces;
using Identity.Domain.Utils;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Seed;

public sealed class DatabaseSeedService(
    ApplicationDbContext context,
    IConfiguration configuration,
    IOptions<OwnerCompanyOptions> ownerCompanyOptions,
    ISecretProtector secretProtector,
    ILogger<DatabaseSeedService> logger)
    : IDatabaseSeedService
{
    private readonly OwnerCompanyOptions _ownerCompany = ownerCompanyOptions.Value;

    public async Task SeedAsync()
    {
        var tenancy = await EnsureSystemTenancyAsync();
        await EnsureAdminUserAsync(tenancy.Id);
    }

    private async Task<Tenancy> EnsureSystemTenancyAsync()
    {
        var tenancy = await context.Set<Tenancy>()
            .SingleOrDefaultAsync(x => x.TipoTenancy == TipoDeTenancy.Master);

        if (tenancy is not null) return tenancy;

        var smtpPassword = configuration["Smtp:Password"];
        var smtpEmail = configuration["OwnerCompany:Email"];

        if (string.IsNullOrWhiteSpace(smtpPassword))
            throw new InvalidOperationException(
                "Configure Smtp:Password.");

        if (string.IsNullOrWhiteSpace(smtpEmail))
            throw new InvalidOperationException(
                "Configure Smtp:Email.");

        tenancy = CreateSystemTenancy(smtpPassword, smtpEmail);
        context.Set<Tenancy>().Add(tenancy);
        await context.SaveChangesAsync();

        logger.LogInformation("Tenancy Master criada com sucesso.");
        return tenancy;
    }

    private Tenancy CreateSystemTenancy(string smtpPassword, string smtpEmail)
    {
        return new Tenancy
        {
            Ativo = TipoTenancyAtivo.Ativo,
            RazaoSocial = _ownerCompany.RazaoSocial,
            Fantasia = _ownerCompany.Fantasia,
            Cnpj = _ownerCompany.Cnpj,
            TipoTenancy = TipoDeTenancy.Master,
            Nome = _ownerCompany.Nome,
            Celular = NumericInputNormalizer.KeepDigits(_ownerCompany.Celular),
            Telefone = null,
            Email = smtpEmail,
            SmtpPassword = secretProtector.Protect(smtpPassword),
            SmtpHost = _ownerCompany.SmtpHost,
            SmtpPort = _ownerCompany.SmtpPort,
            SmtpEnableSsl = true,
            Cep = NumericInputNormalizer.KeepDigits(_ownerCompany.Cep),
            Uf = _ownerCompany.Uf,
            Cidade = _ownerCompany.Cidade,
            Endereco = _ownerCompany.Endereco,
            Bairro = _ownerCompany.Bairro,
            Complemento = null,
            DataInclusao = DateTime.UtcNow
        };
    }

    private async Task EnsureAdminUserAsync(long tenancyId)
    {
        var adminUserName = configuration["AdminSettings:UserName"];

        if (string.IsNullOrWhiteSpace(adminUserName))
            throw new InvalidOperationException("Configure AdminSettings:UserName.");

        var exists = await context.AuthUsers
            .AnyAsync(x => x.UserName == adminUserName);

        if (exists) return;

        var adminUser = configuration.ToEntityMigrateAndSeedDatabase();
        adminUser.TenancyId = tenancyId;

        context.AuthUsers.Add(adminUser);
        await context.SaveChangesAsync();

        logger.LogInformation("Usuário administrador criado com sucesso.");
    }
}