using Identity.Application.DTOs;
using Identity.Application.Mappings;
using Identity.Domain.Common;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Auth.Commands.Update;

public record UpdateCommandHandlerAuthUser(
    IAuthUserRepository repository,
    IMensageriaService mensageriaService,
    ILogger<UpdateCommandHandlerAuthUser> logger)
        : IRequestHandler<UpdateCommandAuthUser, Result<AuthUserDto>>
{
    public async Task<Result<AuthUserDto>> Handle(UpdateCommandAuthUser request, CancellationToken cancellationToken)
    {
        var dadoToUpdate = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (dadoToUpdate == null) return Result<AuthUserDto>.Failure("Usuário não encontrado.");

        var securitySensitiveChange =
            dadoToUpdate.UserName != request.UserName ||
            dadoToUpdate.Email != request.Email ||
            dadoToUpdate.TenancyId != request.TenancyId ||
            dadoToUpdate.Ativo != request.Ativo ||
            dadoToUpdate.TenancyAtiva != request.TenancyAtiva ||
            (request.Role.HasValue && dadoToUpdate.Role != request.Role.Value);

        dadoToUpdate.UpdateFromCommand(request);
        await EnviarEmailAlteracoesAsync(dadoToUpdate, request.NomeRemetente);

        if (securitySensitiveChange)
            await repository.UpdateCredentialsAndRevokeRefreshTokensAsync(dadoToUpdate, cancellationToken);
        else
            await repository.UpdateAsync(dadoToUpdate, cancellationToken);

        return Result<AuthUserDto>.Success(dadoToUpdate.ToDto(), "Usuário atualizado com sucesso.");
    }

    private async Task EnviarEmailAlteracoesAsync(AuthUser dadoToUpdate, string? nomeRemetente)
    {
        try
        {
            var emailRequest = new EnvioEmailRequest(
                dadoToUpdate.Email,
                dadoToUpdate.TenancyId,
                "UsuarioAtualizado",
                new Dictionary<string, object?>
                {
                    ["nome"] = dadoToUpdate.UserName,
                    ["nomeRemetente"] = nomeRemetente
                });

            await mensageriaService.PublicarMensagemAsync(emailRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(
                "[Update AuthUser] Falha ao enfileirar e-mail. ErrorType={ErrorType}",
                ex.GetType().Name);
            throw;
        }
    }
}