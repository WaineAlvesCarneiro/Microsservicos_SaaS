using Identity.Domain.Entities;
using MediatR;

namespace Identity.Application.Features.Auth;

public class AuthLoginQuery : IRequest<AuthUser>
{
    public required string Username { get; set; }
    public required string Password { get; set; }
}