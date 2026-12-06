using Identity.Application.DTOs;
using Identity.Application.Features.Tenancys.Commands.Create;
using Identity.Application.Features.Tenancys.Commands.Update;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Domain.Enums;
using Identity.Domain.Utils;

namespace Identity.Application.Mappings;

public static class TenancyMappingExtensions
{
    public static Tenancy ToEntity(this CreateCommandTenancy request, ISecretProtector secretProtector)
    {
        return new Tenancy
        {
            RazaoSocial = request.RazaoSocial,
            Fantasia = request.Fantasia,
            Cnpj = request.Cnpj?.Replace(".", "").Replace("-", "").Replace("/", "") ?? "",
            TipoTenancy = request.TipoDeCondominio,
            Nome = request.Nome,
            Celular = NumericInputNormalizer.KeepDigits(request.Celular),
            Telefone = NumericInputNormalizer.KeepDigitsOrNull(request.Telefone),
            Email = request.SmtpEmail,
            SmtpPassword = secretProtector.Protect(request.SmtpPassword),
            SmtpHost = request.SmtpHost,
            SmtpPort = request.SmtpPort,
            SmtpEnableSsl = request.SmtpEnableSsl,
            Uf = request.Uf,
            Cidade = request.Cidade,
            Endereco = request.Endereco,
            Bairro = request.Bairro,
            Complemento = request.Complemento,
            Cep = NumericInputNormalizer.KeepDigits(request.Cep),
            DataInclusao = DateTime.Now,
            Ativo = TipoTenancyAtivo.Ativo
        };
    }

    public static bool UpdateFromCommand(this Tenancy tenancy, UpdateCommandTenancy request, ISecretProtector secretProtector)
    {
        bool statusMudou = tenancy.Ativo != request.Ativo;

        if (!string.IsNullOrWhiteSpace(request.SmtpPassword))
            tenancy.SmtpPassword = secretProtector.Protect(request.SmtpPassword);

        if (!string.IsNullOrWhiteSpace(request.SmtpEmail))
            tenancy.Email = request.SmtpEmail;

        tenancy.Ativo = request.Ativo;
        tenancy.RazaoSocial = request.RazaoSocial;
        tenancy.Fantasia = request.Fantasia;
        tenancy.Cnpj = request.Cnpj.Replace(".", "").Replace("-", "").Replace("/", "");
        tenancy.TipoTenancy = request.TipoDeCondominio;
        tenancy.Nome = request.Nome;
        tenancy.Celular = NumericInputNormalizer.KeepDigits(request.Celular);
        tenancy.Telefone = NumericInputNormalizer.KeepDigitsOrNull(request.Telefone);
        tenancy.Email = request.SmtpEmail;
        tenancy.SmtpHost = request.SmtpHost;
        tenancy.SmtpPort = request.SmtpPort;
        tenancy.SmtpEnableSsl = request.SmtpEnableSsl;
        tenancy.Uf = request.Uf;
        tenancy.Cidade = request.Cidade;
        tenancy.Endereco = request.Endereco;
        tenancy.Bairro = request.Bairro;
        tenancy.Cep = NumericInputNormalizer.KeepDigits(request.Cep);
        tenancy.Complemento = request.Complemento;
        tenancy.DataAlteracao = DateTime.Now;

        return statusMudou;
    }

    public static TenancyDto ToDto(this Tenancy d) => new()
    {
        Id = d.Id,
        Ativo = d.Ativo,
        RazaoSocial = d.RazaoSocial,
        Fantasia = d.Fantasia,
        Cnpj = d.Cnpj,
        TipoTenancy = d.TipoTenancy,
        Nome = d.Nome,
        Celular = d.Celular,
        Telefone = d.Telefone ?? "",
        Email = d.Email,
        SmtpHost = d.SmtpHost,
        SmtpPort = d.SmtpPort,
        SmtpEnableSsl = d.SmtpEnableSsl,
        Cep = d.Cep,
        Uf = d.Uf,
        Cidade = d.Cidade,
        Endereco = d.Endereco,
        Bairro = d.Bairro,
        Complemento = d.Complemento,
        DataInclusao = d.DataInclusao,
        DataAlteracao = d.DataAlteracao
    };
}