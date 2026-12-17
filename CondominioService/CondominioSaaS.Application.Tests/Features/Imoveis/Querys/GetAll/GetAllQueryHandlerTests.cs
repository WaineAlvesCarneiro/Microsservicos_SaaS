using CondominioSaaS.Application.DTOs;
using CondominioSaaS.Application.Features.Imoveis.Queries.GetAll;
using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Repositories;
using Moq;

namespace CondominioSaaS.Application.Tests.Features.Imoveis.Querys.GetAll;

public class GetAllQueryHandlerTests
{
    private readonly Mock<IImovelRepository> _repoMock;
    private readonly GetAllQueryHandlerImovel _handler;

    private const long UserTenancyId = 1;

    private readonly List<Imovel> _ficticios =
    [
        new Imovel { Id = 1, Bloco = "A", Apartamento = "101", BoxGaragem = "A1", TenancyId = UserTenancyId },
        new Imovel { Id = 2, Bloco = "B", Apartamento = "202", BoxGaragem = "B2", TenancyId = UserTenancyId  }
    ];   

    public GetAllQueryHandlerTests()
    {
        _repoMock = new Mock<IImovelRepository>();
        _handler = new GetAllQueryHandlerImovel(_repoMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarListaDeImoveisMapeadaParaDto()
    {
        // Arrange
        long idprimeiroDto = 1;
        string blocoPrimeiroDto = "A";
        GetAllQueryImovel query = new(UserTenancyId);
        _repoMock.Setup(repo => repo.GetAllAsync(UserTenancyId, It.IsAny<CancellationToken>())).ReturnsAsync(_ficticios);

        // Act
        Domain.Common.Result<IEnumerable<ImovelDto>> resultado = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);

        List<ImovelDto> dtos = resultado.Dados.ToList();

        Assert.Equal(_ficticios.Count, dtos.Count);

        ImovelDto primeiroDto = dtos.First();

        Assert.IsType<ImovelDto>(primeiroDto);
        Assert.Equal(idprimeiroDto, primeiroDto.Id);
        Assert.Equal(blocoPrimeiroDto, primeiroDto.Bloco);

        _repoMock.Verify(repo => repo.GetAllAsync(UserTenancyId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_QuandoNaoHaImoveis_DeveRetornarListaVazia()
    {
        // Arrange
        GetAllQueryImovel query = new(UserTenancyId);
        _repoMock.Setup(repo => repo.GetAllAsync(UserTenancyId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Imovel>());

        // Act
        Domain.Common.Result<IEnumerable<ImovelDto>> resultado = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);
        Assert.Empty(resultado.Dados);

        _repoMock.Verify(repo => repo.GetAllAsync(UserTenancyId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
