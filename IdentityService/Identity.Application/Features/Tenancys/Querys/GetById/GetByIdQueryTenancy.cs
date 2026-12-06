using Identity.Application.DTOs;
using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Tenancys.Queries.GetById;

public record GetByIdQueryTenancy(long Id) : IRequest<Result<TenancyDto>>;