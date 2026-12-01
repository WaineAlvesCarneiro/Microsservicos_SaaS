using Identity.Application.DTOs;
using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Tenancys.Queries.GetAll;

public record GetAllQueryTenancy(long TenancyId = 0) : IRequest<Result<IEnumerable<TenancyDto>>>
{
    public long IdTenancy => TenancyId;
}