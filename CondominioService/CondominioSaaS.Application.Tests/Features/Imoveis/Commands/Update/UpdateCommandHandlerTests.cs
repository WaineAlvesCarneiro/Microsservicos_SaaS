using CondominioSaaS.Application.Features.Imoveis.Commands.Update;
using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Repositories;
using Moq;

namespace CondominioSaaS.Application.Tests.Features.Imoveis.Commands.Update;

public class UpdateCommandHandlerTests
{
    private readonly Mock<IImovelRepository> _repoMock;
    private readonly UpdateCommandHandlerImovel _handler;

    private const long UserTenancyId = 1;

    private readonly Imovel _existente = new()
    {
        Id = 5,
        Bloco = "Bloco Antigo",
        Apartamento = "100",
        BoxGaragem = "G1",
        TenancyId = UserTenancyId
    };

    public UpdateCommandHandlerTests()
    {
        _repoMock = new Mock<IImovelRepository>();
        _handler = new UpdateCommandHandlerImovel(_repoMock.Object);
    }

    [Fact]
    public async Task Handle_ImovelExistenteEComandoValido_DeveAtualizarERetornarSucessoDto()
    {
        // Arrange
        UpdateCommandImovel command = new()
        {
            Id = 5,
            Bloco = "Bloco Novo",
            Apartamento = "101",
            BoxGaragem = "G2",
            TenancyId = UserTenancyId
        };

        // Act
        _repoMock.Setup(repo => repo.GetByIdAsync(command.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_existente);
        Domain.Common.Result<DTOs.ImovelDto> resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);
        Assert.Equal(command.Bloco, resultado.Dados.Bloco);
        Assert.Equal(command.Apartamento, resultado.Dados.Apartamento);

        _repoMock.Verify(repo => repo.UpdateAsync(
            It.Is<Imovel>(i => i.Id == 5 && i.Bloco == command.Bloco),
            It.IsAny<CancellationToken>()
        ), Times.Once);
    }

    [Fact]
    public async Task Handle_ImovelInexistente_DeveRetornarResultFailure()
    {
        string mensagemEsperada = "Imóvel não encontrado.";
        UpdateCommandImovel command = new()
        {
            Id = 999,
            Bloco = "Qualquer",
            Apartamento = "Qualquer",
            BoxGaragem = "Qualquer",
            TenancyId = UserTenancyId
        };

        _repoMock.Setup(repo => repo.GetByIdAsync(command.Id, It.IsAny<CancellationToken>())).ReturnsAsync((Imovel)null!);
        Domain.Common.Result<DTOs.ImovelDto> resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Contains(mensagemEsperada, resultado.Mensagem);
        Assert.Null(resultado.Dados);

        _repoMock.Verify(repo => repo.UpdateAsync(It.IsAny<Imovel>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
