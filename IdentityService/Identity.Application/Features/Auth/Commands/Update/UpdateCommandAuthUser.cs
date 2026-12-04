using Identity.Application.DTOs;
using Identity.Application.Features.Auth.Commands.ValidatorBase;
using Identity.Domain.Common;
using Identity.Domain.Enums;
using MediatR;
using System.Text.Json.Serialization;

namespace Identity.Application.Features.Auth.Commands.Update;

public class UpdateCommandAuthUser : IRequest<Result<AuthUserDto>>, ICommandBaseAuthUser
{
    public Guid Id { get; set; }
    public TipoUserAtivo Ativo { get; set; }
    public TipoTenancyAtivo TenancyAtiva { get; set; }
    public required long TenancyId { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public TipoRole? Role { get; set; }
    public DateTime DataInclusao { get; set; }
    public DateTime? DataAlteracao { get; set; }
    [JsonIgnore]
    public string? NomeRemetente { get; set; }
}