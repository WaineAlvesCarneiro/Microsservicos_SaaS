using CondominioSaaS.Application.DTOs;
using CondominioSaaS.Domain.Common;
using MediatR;

namespace CondominioSaaS.Application.Features.Moradores.Queries.GetAll;

public record GetAllQueryMorador(
    long? TenancyId = null)
        : IRequest<Result<IEnumerable<MoradorDto>>>
{
    public long? IdTenancy => TenancyId;
}