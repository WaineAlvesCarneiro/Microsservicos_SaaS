using Identity.Application.Features.Auth;
using Identity.Application.Features.Auth.Commands.Create;
using Identity.Application.Features.Auth.Commands.DefinirSenha;
using Identity.Application.Features.Auth.Commands.Delete;
using Identity.Application.Features.Auth.Commands.Logout;
using Identity.Application.Features.Auth.Commands.Update;
using Identity.Application.Features.Auth.Queries.GetAll;
using Identity.Application.Features.Auth.Queries.GetAllPaged;
using Identity.Application.Features.Auth.Queries.GetById;
using Identity.Application.Helpers;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Infrastructure.ServicesJWT;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Identity.API.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController(
    IMediator mediator,
    TokenService tokenService,
    RefreshTokenService refreshTokenService) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("Login")]
    [AllowAnonymous]
    public async Task<IActionResult> LoginAsync([FromBody] AuthLoginRequest request, CancellationToken cancellationToken)
    {
        var query = new AuthLoginQuery { Username = request.Username, Password = request.Password };
        var user = await mediator.Send(query, cancellationToken);

        if (user == null)
            return Unauthorized();

        if (user.TenancyAtiva != TipoTenancyAtivo.Ativo)
            return BadRequest(new { sucesso = false, erro = "O acesso para este Condomínio está suspenso. Procure o suporte." });

        if (user.Ativo != TipoUserAtivo.Ativo)
            return BadRequest(new { sucesso = false, erro = "Seu usuário está inativo." });

        var token = tokenService.GenerateToken(
            user.UserName,
            (TipoRole)user.Role,
            user.TenancyId,
            user.PrimeiroAcesso,
            (TipoUserAtivo)user.Ativo,
            (TipoTenancyAtivo)user.TenancyAtiva,
            user.TokenVersion
        );
        var refreshToken = await refreshTokenService.CreateAsync(user, cancellationToken);
        SetTokenResponseHeaders();

        return Ok(new
        {
            token,
            accessToken = token,
            refreshToken,
            sucesso = true,
            primeiroAcesso = user.PrimeiroAcesso
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await refreshTokenService.RefreshAsync(request.RefreshToken, cancellationToken);

        if (result is null)
            return Unauthorized(new { sucesso = false, erro = "Refresh token inválido, expirado ou revogado." });

        var user = result.Value.User;

        if (user.TenancyAtiva != TipoTenancyAtivo.Ativo)
            return BadRequest(new { sucesso = false, erro = "O acesso para este Condomínio está suspenso. Procure o suporte." });

        if (user.Ativo != TipoUserAtivo.Ativo)
            return BadRequest(new { sucesso = false, erro = "Seu usuário está inativo." });

        var token = tokenService.GenerateToken(
            user.UserName,
            user.Role,
            user.TenancyId,
            user.PrimeiroAcesso,
            user.Ativo,
            user.TenancyAtiva,
            user.TokenVersion
        );
        SetTokenResponseHeaders();

        return Ok(new
        {
            token,
            accessToken = token,
            refreshToken = result.Value.RefreshToken,
            sucesso = true,
            primeiroAcesso = user.PrimeiroAcesso
        });
    }

    private void SetTokenResponseHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }

    public record RefreshTokenRequest(string RefreshToken);

    // Logout é autenticado pelo Refresh Token.
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> LogoutAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new LogoutCommand(request.RefreshToken), cancellationToken);

        return result.Sucesso
            ? NoContent()
            : Unauthorized(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "PermitirTrocaSenha")]
    [HttpPost("definir-senha-permanente")]
    public async Task<IActionResult> DefinirSenha([FromBody] DefinirSenhaRequest request, CancellationToken cancellationToken)
    {
        var username = User.Identity?.Name;

        if (string.IsNullOrEmpty(username))
            return Unauthorized(new { sucesso = false, erro = "Sessão inválida." });

        var command = new DefinirSenhaCommand
        {
            UserName = username,
            NovaSenha = request.NovaSenha
        };

        var result = await mediator.Send(command, cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados, mensagem = result.Mensagem })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    public record DefinirSenhaRequest(string NovaSenha);

    [Authorize(Policy = "TenancyAdmin")]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken, [FromQuery] long TenancyId = 0)
    {
        var effectiveTenancyId = User.IsSuporte() ? TenancyId : User.GetTenancyId();
        var result = await mediator.Send(new GetAllQueryAuthUser(TenancyId: effectiveTenancyId), cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpGet("paginado")]
    public async Task<IActionResult> GetAllPagedAsync(CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 5,
        [FromQuery] string? sortBy = "Id",
        [FromQuery] string? direction = "ASC",
        [FromQuery] long TenancyId = 0,
        [FromQuery] string? userName = null)
    {
        var effectiveTenancyId = User.IsSuporte() ? TenancyId : User.GetTenancyId();
        var query = new GetAllPagedQueryAuthUser(
            Page: page,
            PageSize: pageSize,
            SortBy: sortBy ?? "Id",
            Direction: direction ?? "ASC",
            TenancyId: effectiveTenancyId,
            UserName: userName);

        var result = await mediator.Send(query, cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetByIdQueryAuthUser(id), cancellationToken);

        if (result.Sucesso && !User.IsSuporte() && result.Dados?.TenancyId != User.GetTenancyId())
            return NotFound(new { sucesso = false, erro = "Usuário não encontrado." });

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : NotFound(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpPost("criar-usuario")]
    public async Task<IActionResult> Post([FromBody] CreateCommandAuthUser command, CancellationToken cancellationToken)
    {
        if (!User.IsSuporte())
            command.TenancyId = User.GetTenancyId();

        command.NomeRemetente = User.Identity?.Name;
        var result = await mediator.Send(command, cancellationToken);

        if (!result.Sucesso)
            return BadRequest(new { sucesso = false, erro = result.Mensagem });

        return CreatedAtAction(nameof(GetById), new { id = result.Dados!.Id }, new
        {
            sucesso = true,
            dados = result.Dados
        });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(Guid id, [FromBody] UpdateCommandAuthUser command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("O ID da URL não corresponde ao ID do corpo da requisição.");

        if (!User.IsSuporte())
        {
            command.Role = null;
            command.TenancyId = User.GetTenancyId();
        }

        command.NomeRemetente = User.Identity?.Name;
        var result = await mediator.Send(command, cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCommandAuthUser(id), cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }
}