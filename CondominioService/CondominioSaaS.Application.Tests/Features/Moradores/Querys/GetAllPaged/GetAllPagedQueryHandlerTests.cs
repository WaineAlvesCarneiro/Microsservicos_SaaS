using CondominioSaaS.Application.DTOs;
using CondominioSaaS.Application.Features.Moradores.Queries.GetAllPaged;
using CondominioSaaS.Domain.Common;
using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Repositories;
using Moq;
using DateTime = System.DateTime;

namespace CondominioSaaS.Application.Tests.Features.Moradores.Querys.GetAllPaged;

public class GetAllPagedQueryHandlerTests
{
    private readonly Mock<IMoradorRepository> _repoMock;
    private readonly GetAllPagedQueryHandlerMorador _handler;

    private const long UserTenancyId = 1;

    private readonly List<Morador> _pagina1 = new List<Morador>
    {
        new Morador
        {
            Id = 11, Nome = "Morador 11", Celular = "85991234567", Email = "m11@cond.com", IsProprietario = true,
            DataEntrada = DateOnly.FromDateTime(new DateTime(2023, 11, 1)), DataInclusao = new DateTime(2023, 11, 1),
            ImovelId = 5, TenancyId = UserTenancyId, Imovel = new Imovel { Id = 5, Bloco = "C", Apartamento = "301", BoxGaragem = "134", TenancyId = UserTenancyId}
        },
        new Morador
        {
            Id = 12, Nome = "Morador 12", Celular = "31991234567", Email = "m12@cond.com", IsProprietario = false,
            DataEntrada = DateOnly.FromDateTime(new DateTime(2023, 11, 2)), DataInclusao = new DateTime(2023, 11, 2), TenancyId = UserTenancyId
        }
    };

    private const int Page = 1;
    private const int PageSize = 10;
    private const string? SortBy = "Id";
    private const string? Direction = "ASC";

    private const int TOTAL_REGISTROS = 2;

    public GetAllPagedQueryHandlerTests()
    {
        _repoMock = new Mock<IMoradorRepository>();
        _handler = new GetAllPagedQueryHandlerMorador(_repoMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarPagedResultComDadosCorretos()
    {
        // Arrange
        string expectedFirstNome = "Morador 11";

        var query = new GetAllPagedQueryMorador(
            Page: Page,
            PageSize: PageSize,
            SortBy: SortBy,
            Direction: Direction!,
            TenancyId: UserTenancyId
        );

        _repoMock.Setup(repo => repo.GetAllPagedAsync(
            Page,
            PageSize,
            SortBy,
            Direction,
            UserTenancyId,
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((_pagina1, TOTAL_REGISTROS));

        // Act
        Result<PagedResult<MoradorDto>> resultado = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);

        PagedResult<MoradorDto> pagedResult = resultado.Dados;

        Assert.Equal(TOTAL_REGISTROS, pagedResult.TotalCount);
        Assert.Equal(Page, pagedResult.PageIndex);
        Assert.Equal(PageSize, pagedResult.PageSize);
        Assert.Equal(_pagina1.Count, pagedResult.Items.Count());
        Assert.Equal(expectedFirstNome, pagedResult.Items.First().Nome);
        Assert.IsType<PagedResult<MoradorDto>>(pagedResult);

        _repoMock.Verify(repo => repo.GetAllPagedAsync(
            Page,
            PageSize,
            SortBy,
            Direction,
            UserTenancyId,
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()),
            Times.Once);

        var primeiroDto = pagedResult.Items.First();

        Assert.Equal("Morador 11", primeiroDto.Nome);
        Assert.Equal(DateOnly.FromDateTime(new DateTime(2023, 11, 1)), primeiroDto.DataEntrada);
        Assert.NotNull(primeiroDto.ImovelDto);
        Assert.Equal("C", primeiroDto.ImovelDto.Bloco);
    }

    [Fact]
    public async Task Handle_QuandoRetornaListaVazia_DeveRetornarPagedResultVazio()
    {
        const int totalZero = 0;
        var query = new GetAllPagedQueryMorador();
        _repoMock.Setup(repo => repo.GetAllPagedAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((new List<Morador>(), totalZero));
        var resultado = await _handler.Handle(query, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);
        Assert.Equal(totalZero, resultado.Dados.TotalCount);
        Assert.Empty(resultado.Dados.Items);
    }
}