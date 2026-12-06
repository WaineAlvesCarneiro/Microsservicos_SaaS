using Identity.Application.DTOs;
using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Auth.Queries.GetById;

public record GetByIdQueryAuthUser(Guid Id) : IRequest<Result<AuthUserDto>>;