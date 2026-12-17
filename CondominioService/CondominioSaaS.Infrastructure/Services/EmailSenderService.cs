using CondominioSaaS.Application.Helpers;
using CondominioSaaS.Domain.Interfaces;
using CondominioSaaS.Domain.Repositories;
using CondominioSaaS.Domain.Entities;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace CondominioSaaS.Infrastructure.Services;

public class EmailSenderService(
    ITenancyRepository tenancyRepository,
    ILogger<EmailSenderService> logger,
    IMemoryCache cache)
        : IEmailSenderService
{
    public async Task<bool> EnviarSmtpAsync(string para, string assunto, string corpo, long tenancyId)
    {
        var (flowControl, value, tenancy) = await GetOrCreateTenancy(tenancyId);
        if (!flowControl) return value;

        try
        {
            var email = MontarMensagem(para, assunto, corpo, tenancy!);
            await DispararEmailAsync(email, tenancy!);

            logger.LogInformation("[SMTP] E-mail enviado com sucesso para {Destino}", para);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[SMTP] Falha ao disparar e-mail para {Destino} via host {Host}", para, tenancy!.Host);
            return false;
        }
    }


    private async Task<(bool flowControl, bool value, Tenancy? tenancy)> GetOrCreateTenancy(long tenancyId)
    {
        var tenancy = await cache.GetOrCreateAsync($"tenancy_smtp_{tenancyId}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            logger.LogInformation("Buscando configurações de SMTP no banco para tenancy {Id}", tenancyId);
            return tenancyRepository.GetByIdAsync(tenancyId);
        });

        if (tenancy == null || string.IsNullOrEmpty(tenancy.Senha))
        {
            logger.LogError("[SMTP] Configurações não encontradas para tenancy {Id}", tenancyId);
            return (flowControl: false, value: false, tenancy: null);
        }

        return (flowControl: true, value: default, tenancy: tenancy);
    }

    private static MimeMessage MontarMensagem(string para, string assunto, string corpo, Domain.Entities.Tenancy tenancy)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(tenancy.Fantasia, tenancy.Email));
        email.To.Add(new MailboxAddress("", para));
        email.Subject = assunto;
        email.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = corpo };
        return email;
    }

    private static async Task DispararEmailAsync(MimeMessage email, Domain.Entities.Tenancy tenancy)
    {
        using var smtp = new SmtpClient();
        smtp.Timeout = 15002;

        string senhaReal = EncryptionHelper.Decrypt(tenancy.Senha!);

        await smtp.ConnectAsync(tenancy.Host, tenancy.Porta, MailKit.Security.SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(tenancy.Email, senhaReal);

        await smtp.SendAsync(email);
        await smtp.DisconnectAsync(true);
    }
}