using Identity.Application.DTOs;
using Identity.Application.Helpers;
using Identity.Application.Mappings;
using Identity.Domain.Common;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Auth.Commands.Create;

public record CreateCommandHandlerAuthUser(
    IAuthUserRepository repository,
    IMensageriaService mensageriaService,
    ILogger<CreateCommandHandlerAuthUser> logger)
        : IRequestHandler<CreateCommandAuthUser, Result<AuthUserDto>>
{
    public async Task<Result<AuthUserDto>> Handle(CreateCommandAuthUser request, CancellationToken cancellationToken)
    {
        int quantidadeDeCaracteresSenhaAleatoria = 5;
        string senhaTemporaria = PasswordHasher.GerarSenhaAleatoria(quantidadeDeCaracteresSenhaAleatoria);
        AuthUser dado = request.ToEntity(senhaTemporaria);
        await EnviarEmailBoasVindasAsync(dado, senhaTemporaria, request.NomeRemetente);
        await repository.CreateAsync(dado, cancellationToken);

        return Result<AuthUserDto>.Success(dado.ToDto(), "Usuário criado com sucesso.");
    }

    private async Task EnviarEmailBoasVindasAsync(AuthUser dado, string senhaTemporaria, string? nomeRemetente)
    {
        try
        {
            var emailRequest = new EnvioEmailRequest(
                dado.Email,
                dado.TenancyId,
                "PrimeiroAcesso",
                new Dictionary<string, object?>
                {
                    ["nome"] = dado.UserName,
                    ["senhaTemporaria"] = senhaTemporaria,
                    ["nomeRemetente"] = nomeRemetente
                });

            await mensageriaService.PublicarMensagemAsync(emailRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(
                "[Create AuthUser] Falha ao enfileirar e-mail. ErrorType={ErrorType}",
                ex.GetType().Name);
            throw;
        }
    }
}