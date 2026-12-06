using Identity.Application.DTOs;
using Identity.Application.Features.Tenancys.Commands.ValidatorBase;
using Identity.Domain.Common;
using Identity.Domain.Enums;
using MediatR;
using System.Text.Json.Serialization;

namespace Identity.Application.Features.Tenancys.Commands.Create;

public class CreateCommandTenancy : IRequest<Result<TenancyDto>>, ICommandBaseTenancy
{
    public long Id { get; set; }
    public TipoTenancyAtivo Ativo { get; set; }
    public required string RazaoSocial { get; set; }
    public required string Fantasia { get; set; }
    public required string Cnpj { get; set; }
    public TipoDeTenancy TipoDeCondominio { get; set; }
    public required string Nome { get; set; }
    public required string Celular { get; set; }
    public string? Telefone { get; set; }
    public required string SmtpEmail { get; set; }
    public required string SmtpHost { get; set; }
    public int SmtpPort { get; set; }
    public required string SmtpPassword { get; set; }
    public bool SmtpEnableSsl { get; set; }
    public required string Cep { get; set; }
    public required string Uf { get; set; }
    public required string Cidade { get; set; }
    public required string Endereco { get; set; }
    public required string Bairro { get; set; }
    public string? Complemento { get; set; }
    public DateTime DataInclusao { get; set; }
    public DateTime? DataAlteracao { get; set; }
    [JsonIgnore]
    public string? NomeRemetente { get; set; }
}