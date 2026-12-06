using Identity.Application.DTOs;
using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Auth.Queries.GetAll;

public record GetAllQueryAuthUser(long TenancyId = 0) : IRequest<Result<IEnumerable<AuthUserDto>>>
{
    public long IdTenancy => TenancyId;
}