using Identity.Application.DTOs;
using Identity.Application.Mappings;
using Identity.Domain.Common;
using Identity.Domain.Repositories;
using MediatR;

namespace Identity.Application.Features.Auth.Queries.GetById;

public class GetByIdQueryHandlerAuthUser(IAuthUserRepository repository)
    : IRequestHandler<GetByIdQueryAuthUser, Result<AuthUserDto>>
{
    public async Task<Result<AuthUserDto>> Handle(GetByIdQueryAuthUser request, CancellationToken cancellationToken)
    {
        var dado = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (dado is null) return Result<AuthUserDto>.Failure("Usuário não encontrado.");

        return Result<AuthUserDto>.Success(dado.ToDto());
    }
}