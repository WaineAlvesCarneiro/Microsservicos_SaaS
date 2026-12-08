using Identity.API.Controllers.ApiBase;
using Identity.Application.Features.Tenancys.Commands.Create;
using Identity.Application.Features.Tenancys.Commands.Delete;
using Identity.Application.Features.Tenancys.Commands.Update;
using Identity.Application.Features.Tenancys.Queries.GetAll;
using Identity.Application.Features.Tenancys.Queries.GetAllPaged;
using Identity.Application.Features.Tenancys.Queries.GetById;
using Identity.Application.Helpers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("[controller]")]
public class TenancyController(IMediator mediator) : ApiBaseController
{
    [Authorize(Policy = "SuportePolicy")]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken, [FromQuery] long tenancyId = 0)
    {
        var effectiveTenancyId = User.IsSuporte() ? tenancyId : UserTenancyId;
        var result = await mediator.Send(new GetAllQueryTenancy(TenancyId: effectiveTenancyId), cancellationToken);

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
        [FromQuery] string? razaoSocial = null,
        [FromQuery] string? cnpj = null)
    {
        var query = new GetAllPagedQueryTenancy(
            Page: page,
            PageSize: pageSize,
            SortBy: sortBy ?? "Id",
            Direction: direction ?? "ASC",
            RazaoSocial: razaoSocial,
            Cnpj: cnpj);

        var result = await mediator.Send(query, cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetByIdQueryTenancy(id), cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : NotFound(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CreateCommandTenancy command, CancellationToken cancellationToken)
    {
        command.NomeRemetente = UserName;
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
    public async Task<IActionResult> Put(long id, [FromBody] UpdateCommandTenancy command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest("O ID da URL não corresponde ao ID do corpo da requisição.");
        }

        command.NomeRemetente = UserName;
        var result = await mediator.Send(command, cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Policy = "TenancyAdmin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCommandTenancy(id), cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }
}