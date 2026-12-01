using Identity.Domain.Common;
using MediatR;

namespace Identity.Application.Features.Tenancys.Commands.Delete;

public record DeleteCommandTenancy(long Id) : IRequest<Result>;