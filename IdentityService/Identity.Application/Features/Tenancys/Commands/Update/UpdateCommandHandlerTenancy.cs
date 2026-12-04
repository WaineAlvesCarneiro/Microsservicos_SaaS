using Identity.Application.DTOs;
using Identity.Application.Mappings;
using Identity.Domain.Common;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Tenancys.Commands.Update;

public class UpdateCommandHandlerTenancy(
    ITenancyRepository repository,
    IAuthUserRepository authUserRepository,
    ISmtpPasswordProtector passwordProtector,
    IMensageriaService mensageriaService,
    ILogger<UpdateCommandHandlerTenancy> logger)
        : IRequestHandler<UpdateCommandTenancy, Result<TenancyDto>>
{
    public async Task<Result<TenancyDto>> Handle(UpdateCommandTenancy request, CancellationToken cancellationToken)
    {
        var dadoToUpdate = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (dadoToUpdate == null) return Result<TenancyDto>.Failure("Tenancy não encontrada.");

        bool statusMudou = dadoToUpdate.UpdateFromCommand(request, passwordProtector);
        await EnviarEmailAlteracoesAsync(dadoToUpdate, request.NomeRemetente);
        await repository.UpdateAsync(dadoToUpdate, cancellationToken);

        if (statusMudou) await SincronizarStatusUsuariosAsync(dadoToUpdate.Id, request.Ativo, cancellationToken);

        return Result<TenancyDto>.Success(dadoToUpdate.ToDto(), "Tenancy atualizada com sucesso.");
    }

    private async Task EnviarEmailAlteracoesAsync(Tenancy dadoToUpdate, string? nomeRemetente)
    {
        var emailRequest = new EnvioEmailRequest(
            dadoToUpdate.Email,
            dadoToUpdate.Id,
            "TenancyAtualizada",
            new Dictionary<string, object?>
            {
                ["nome"] = dadoToUpdate.RazaoSocial,
                ["nomeRemetente"] = nomeRemetente
            });

        await mensageriaService.PublicarMensagemAsync(emailRequest);
    }

    private async Task SincronizarStatusUsuariosAsync(long tenancyId, TipoTenancyAtivo novoStatus, CancellationToken cancellationToken)
    {
        var usuarios = await authUserRepository.GetByTenancyIdAsync(tenancyId, cancellationToken);

        foreach (var usuario in usuarios)
        {
            usuario.TenancyAtiva = novoStatus;
            usuario.DataAlteracao = DateTime.Now;
            await authUserRepository.UpdateCredentialsAndRevokeRefreshTokensAsync(usuario, cancellationToken);
        }

        logger.LogInformation("[Update Status Usuarios] Status de {Qtd} usuários sincronizados com a tenancy {Id}", usuarios.Count(), tenancyId);
    }
}