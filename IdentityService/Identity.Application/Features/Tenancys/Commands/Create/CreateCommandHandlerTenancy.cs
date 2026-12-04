using Identity.Application.DTOs;
using Identity.Application.Mappings;
using Identity.Domain.Common;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Tenancys.Commands.Create;

public record CreateCommandHandlerTenancy(
    ITenancyRepository repository,
    ISmtpPasswordProtector passwordProtector,
    IMensageriaService mensageriaService,
    ILogger<CreateCommandHandlerTenancy> logger)
        : IRequestHandler<CreateCommandTenancy, Result<TenancyDto>>
{
    public async Task<Result<TenancyDto>> Handle(CreateCommandTenancy request, CancellationToken cancellationToken)
    {
        Tenancy dado = request.ToEntity(passwordProtector);
        await EnviarEmailBoasVindasAsync(dado, request.NomeRemetente, cancellationToken);
        await repository.CreateAsync(dado, cancellationToken);

        return Result<TenancyDto>.Success(dado.ToDto(), "Tenancy criada com sucesso.");
    }

    private async Task EnviarEmailBoasVindasAsync(Tenancy dado, string? nomeRemetente, CancellationToken cancellationToken)
    {
        var emailRequest = new EnvioEmailRequest(
            dado.Email,
            dado.Id,
            "TenancyCriada",
            new Dictionary<string, object?>
            {
                ["nome"] = dado.RazaoSocial,
                ["nomeRemetente"] = nomeRemetente
            });

        await mensageriaService.PublicarMensagemAsync(emailRequest, dado, cancellationToken);
    }
}