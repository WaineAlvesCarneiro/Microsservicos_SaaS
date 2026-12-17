using CondominioSaaS.API.Controllers.ApiBase;
using CondominioSaaS.Application.Features.Moradores.Commands.Create;
using CondominioSaaS.Application.Features.Moradores.Commands.Delete;
using CondominioSaaS.Application.Features.Moradores.Commands.Update;
using CondominioSaaS.Application.Features.Moradores.Queries.GetAll;
using CondominioSaaS.Application.Features.Moradores.Queries.GetAllPaged;
using CondominioSaaS.Application.Features.Moradores.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CondominioSaaS.API.Controllers;

[ApiController]
[Route("[controller]")]
public class MoradorController(IMediator mediator) : ApiBaseController
{
    [Authorize(Roles = "Sindico, Porteiro")]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken,
        [FromQuery] long? tenancyId = null)
    {
        var result = await mediator.Send(new GetAllQueryMorador(
            TenancyId: Convert.ToInt64(tenancyId)), cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Roles = "Sindico, Porteiro")]
    [HttpGet("paginado")]
    public async Task<IActionResult> GetAllPagedAsync(CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 5,
        [FromQuery] string? sortBy = "Id",
        [FromQuery] string? direction = "ASC",
        [FromQuery] long? tenancyId = null,
        [FromQuery] string? nome = null)
    {
        var query = new GetAllPagedQueryMorador(
            Page: page,
            PageSize: pageSize,
            SortBy: sortBy ?? "Id",
            Direction: direction ?? "ASC",
            TenancyId: tenancyId,
            Nome: nome);

        var result = await mediator.Send(query, cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Roles = "Sindico, Porteiro")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetByIdQueryMorador(id), cancellationToken);

        return result.Sucesso
            ? Ok(new { sucesso = true, dados = result.Dados })
            : NotFound(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Roles = "Sindico")]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CreateCommandMorador command, CancellationToken cancellationToken)
    {
        command.TenancyId = UserTenancyId;

        var result = await mediator.Send(command, cancellationToken);

        if (!result.Sucesso)
            return BadRequest(new { sucesso = false, erro = result.Mensagem });

        return CreatedAtAction(nameof(GetById), new { id = result.Dados!.Id }, new
        {
            sucesso = true,
            dados = result.Dados
        });
    }

    [Authorize(Roles = "Sindico")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] UpdateCommandMorador command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest("O ID da URL não corresponde ao ID do corpo da requisição.");
        }
        command.TenancyId = UserTenancyId;

        var result = await mediator.Send(command, cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }

    [Authorize(Roles = "Sindico")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCommandMorador(id), cancellationToken);

        return result.Sucesso
            ? NoContent()
            : BadRequest(new { sucesso = false, erro = result.Mensagem });
    }
}