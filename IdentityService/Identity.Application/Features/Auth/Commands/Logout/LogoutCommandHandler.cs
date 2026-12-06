using Identity.Application.Helpers;
using Identity.Domain.Common;
using Identity.Domain.Repositories;
using MediatR;

namespace Identity.Application.Features.Auth.Commands.Logout;

public class LogoutCommandHandler(IRefreshTokenRepository refreshTokenRepository)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Result.Failure("Refresh token inválido.");

        var token = await refreshTokenRepository.GetByHashAsync(
            RefreshTokenHasher.Hash(request.RefreshToken),
            cancellationToken);

        if (token is null)
            return Result.Failure("Refresh token inválido.");

        await refreshTokenRepository.RevokeFamilyAsync(token.FamilyId, cancellationToken);
        return Result.Success("Sessão encerrada com sucesso.");
    }
}
