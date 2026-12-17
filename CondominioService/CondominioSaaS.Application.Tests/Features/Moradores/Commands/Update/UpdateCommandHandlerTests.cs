using CondominioSaaS.Application.Features.Moradores.Commands.Update;
using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Interfaces;
using CondominioSaaS.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Moq;
using DateTime = System.DateTime;

namespace CondominioSaaS.Application.Tests.Features.Moradores.Commands.Update;

public class UpdateCommandHandlerTests
{
    private readonly Mock<IMoradorRepository> _repoMock;
    private readonly Mock<IImovelRepository> _imovelRepoMock;
    private readonly Mock<IMensageriaService> _mensageriaMock;
    private readonly Mock<IEmailTemplateService> _emailTemplateServiceMock;
    private readonly Mock<ILogger<UpdateCommandHandlerMorador>> _loggerMock;
    private readonly UpdateCommandHandlerMorador _handler;

    private const long UserTenancyId = 1;

    private const int ID_EXISTENTE = 5;
    private const int IMOVEL_ID_VALIDO = 1;
    private const int IMOVEL_ID_NOVO = 2;

    private readonly Imovel _imovelValido = new Imovel {
        Id = IMOVEL_ID_VALIDO,
        Bloco = "01",
        Apartamento = "101",
        BoxGaragem = "224",
        TenancyId = UserTenancyId
    };
    private readonly Imovel _imovelNovo = new Imovel {
        Id = IMOVEL_ID_NOVO,
        Bloco = "09",
        Apartamento = "302",
        BoxGaragem = "134",
        TenancyId = UserTenancyId
    };

    private readonly Morador _existente = new Morador
    {
        Id = ID_EXISTENTE,
        Nome = "Morador Antigo",
        Celular = "00000000000",
        Email = "antigo@old.com",
        IsProprietario = true,
        DataEntrada = DateOnly.FromDateTime(new DateTime(2023, 1, 10, 10, 0, 0)),
        DataInclusao = new DateTime(2023, 1, 10, 10, 0, 0),
        ImovelId = IMOVEL_ID_VALIDO,
        Imovel = new Imovel {
            Id = IMOVEL_ID_VALIDO,
            Bloco = "01",
            Apartamento = "101",
            BoxGaragem = "224"
        },
        TenancyId = UserTenancyId
    };

    public UpdateCommandHandlerTests()
    {
        _repoMock = new Mock<IMoradorRepository>();
        _imovelRepoMock = new Mock<IImovelRepository>();
        _mensageriaMock = new Mock<IMensageriaService>();
        _emailTemplateServiceMock = new Mock<IEmailTemplateService>();
        _loggerMock = new Mock<ILogger<UpdateCommandHandlerMorador>>();

        _handler = new UpdateCommandHandlerMorador(
            _repoMock.Object,
            _imovelRepoMock.Object,
            _mensageriaMock.Object,
            _emailTemplateServiceMock.Object,
            _loggerMock.Object
        );

        _imovelRepoMock.Setup(repo => repo.GetByIdAsync(IMOVEL_ID_VALIDO, It.IsAny<CancellationToken>())).ReturnsAsync(_imovelValido);
        _imovelRepoMock.Setup(repo => repo.GetByIdAsync(IMOVEL_ID_NOVO, It.IsAny<CancellationToken>())).ReturnsAsync(_imovelNovo);
        _repoMock.Setup(repo => repo.GetByIdAsync(ID_EXISTENTE, It.IsAny<CancellationToken>())).ReturnsAsync(_existente);
        _repoMock.Setup(repo => repo.UpdateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private UpdateCommandMorador GetValidCommand() => new()
    {
        Id = ID_EXISTENTE,
        Nome = "Morador Novo",
        Celular = "21991234567",
        Email = "novo@new.com",
        IsProprietario = false,
        DataEntrada = _existente.DataEntrada,
        DataInclusao = _existente.DataInclusao,
        DataSaida = null,
        DataAlteracao = DateTime.Now,
        ImovelId = IMOVEL_ID_NOVO,
        TenancyId = UserTenancyId
    };

    [Fact]
    public async Task Handle_ComandoValido_DeveAtualizarDadosERetornarSucesso()
    {
        var command = GetValidCommand();
        var resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal("Morador atualizado com sucesso.", resultado.Mensagem);
        Assert.Equal(command.Nome, resultado.Dados!.Nome);
        Assert.Equal(IMOVEL_ID_NOVO, resultado.Dados.ImovelId);

        _repoMock.Verify(repo => repo.UpdateAsync(
            It.Is<Morador>(m => m.Nome == command.Nome && m.ImovelId == IMOVEL_ID_NOVO),
            It.IsAny<CancellationToken>()
        ), Times.Once);
    }

    [Fact]
    public async Task Handle_MoradorInexistente_DeveRetornarFalha()
    {
        const int moradorIdInexistente = 99;
        var command = GetValidCommand();
        command.Id = moradorIdInexistente;
        _repoMock.Setup(repo => repo.GetByIdAsync(moradorIdInexistente, It.IsAny<CancellationToken>())).ReturnsAsync((Morador)null!);
        var resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Contains("Morador não encontrado.", resultado.Mensagem);

        _repoMock.Verify(repo => repo.UpdateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ImovelParaAtualizacaoInexistente_DeveRetornarFalha()
    {
        const long imovelIdInexistente = 99;
        var command = GetValidCommand();
        command.ImovelId = imovelIdInexistente;
        _imovelRepoMock.Setup(repo => repo.GetByIdAsync(imovelIdInexistente, It.IsAny<CancellationToken>())).ReturnsAsync((Imovel)null!);
        var resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Contains("O imóvel informado não existe.", resultado.Mensagem);

        _repoMock.Verify(repo => repo.UpdateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ComDataSaida_DeveAtualizarDataSaidaComHora()
    {
        var dataSaida = DateTime.Now.AddDays(-1);
        var command = GetValidCommand();
        command.DataSaida = DateOnly.FromDateTime(dataSaida);
        Morador? moradorCapturado = null;
        _repoMock.Setup(repo => repo.UpdateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()))
            .Callback<Morador, CancellationToken>((m, token) => moradorCapturado = m)
            .Returns(Task.CompletedTask);

        await _handler.Handle(command, CancellationToken.None);

        Assert.NotNull(moradorCapturado);
        Assert.Equal(dataSaida.Year, moradorCapturado.DataSaida!.Value.Year);
        Assert.Equal(dataSaida.Month, moradorCapturado.DataSaida.Value.Month);
        Assert.Equal(dataSaida.Day, moradorCapturado.DataSaida.Value.Day);
    }
}
