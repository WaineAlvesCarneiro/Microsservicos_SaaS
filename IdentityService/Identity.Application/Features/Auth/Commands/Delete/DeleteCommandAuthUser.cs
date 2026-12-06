using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Auth.Commands.Delete;

public record DeleteCommandAuthUser(Guid Id) : IRequest<Result>;