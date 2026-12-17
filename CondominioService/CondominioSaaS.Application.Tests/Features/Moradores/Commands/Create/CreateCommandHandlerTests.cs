using CondominioSaaS.Application.Features.Tenancys.Commands.Create;
using CondominioSaaS.Application.Features.Moradores.Commands.Create;
using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Interfaces;
using CondominioSaaS.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using DateTime = System.DateTime;

namespace CondominioSaaS.Application.Tests.Features.Moradores.Commands.Create;

public class CreateCommandHandlerTests
{
    private readonly Mock<IMoradorRepository> _repoMock;
    private readonly Mock<IImovelRepository> _imovelRepoMock;
    private readonly Mock<IMensageriaService> _mensageriaMock;
    private readonly Mock<IEmailTemplateService> _emailTemplateServiceMock;
    private readonly Mock<ILogger<CreateCommandHandlerMorador>> _loggerMock;
    private readonly CreateCommandHandlerMorador _handler;

    private const long UserTenancyId = 1;
    private const int IMOVEL_ID_VALIDO = 1;

    private readonly Imovel _imovelValido = new Imovel {
        Id = IMOVEL_ID_VALIDO,
        Bloco = "01",
        Apartamento = "101",
        BoxGaragem = "224",
        TenancyId = UserTenancyId
    };

    public CreateCommandHandlerTests()
    {
        _repoMock = new Mock<IMoradorRepository>();
        _imovelRepoMock = new Mock<IImovelRepository>();
        _mensageriaMock = new Mock<IMensageriaService>();
        _emailTemplateServiceMock = new Mock<IEmailTemplateService>();
        _loggerMock = new Mock<ILogger<CreateCommandHandlerMorador>>();

        _handler = new CreateCommandHandlerMorador(
            _repoMock.Object,
            _imovelRepoMock.Object,
            _mensageriaMock.Object,
            _emailTemplateServiceMock.Object,
            _loggerMock.Object
        );
        _imovelRepoMock.Setup(repo => repo.GetByIdAsync(IMOVEL_ID_VALIDO, It.IsAny<CancellationToken>())).ReturnsAsync(_imovelValido);
        _repoMock.Setup(repo => repo.CreateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()))
            .Callback<Morador, CancellationToken>((morador, token) => morador.Id = 5)
            .Returns(Task.CompletedTask);
    }

    private CreateCommandMorador GetValidCommand() => new()
    {
        Nome = "Maria Teste",
        Celular = "21991234567",
        Email = "maria@teste.com",
        IsProprietario = false,
        DataEntrada = DateOnly.FromDateTime(DateTime.Now),
        DataInclusao = DateTime.Now,
        ImovelId = IMOVEL_ID_VALIDO,
        TenancyId = UserTenancyId
    };

    [Fact]
    public async Task Handle_ComandoValidoEImovelExiste_DeveCriarMoradorEPublicarEvento()
    {
        var command = GetValidCommand();
        var resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);
        Assert.Equal(5, resultado.Dados.Id);

        _repoMock.Verify(repo => repo.CreateAsync(
            It.Is<Morador>(m => m.Nome == command.Nome),
            It.IsAny<CancellationToken>()
            ), Times.Once);
    }


    [Fact]
    public async Task Handle_ImovelInexistente_DeveRetornarFalhaENaoCriarMorador()
    {
        const long ImovelIdInexistente = 99;
        var command = GetValidCommand();
        command.ImovelId = ImovelIdInexistente;

        _imovelRepoMock.Setup(repo => repo.GetByIdAsync(ImovelIdInexistente, It.IsAny<CancellationToken>())).ReturnsAsync((Imovel)null!);
        var resultado = await _handler.Handle(command, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Contains("O imóvel informado não existe.", resultado.Mensagem);

        _repoMock.Verify(repo => repo.CreateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DeveMapearDataEntradaEInclusaoCorretamente()
    {
        var dataEntrada = new DateTime(2023, 10, 5);
        var command = GetValidCommand();
        command.DataEntrada = DateOnly.FromDateTime(dataEntrada);

        Morador? moradorCapturado = null;
        _repoMock.Setup(repo => repo.CreateAsync(It.IsAny<Morador>(), It.IsAny<CancellationToken>()))
            .Callback<Morador, CancellationToken>((m, token) => moradorCapturado = m)
            .Returns(Task.CompletedTask);

        await _handler.Handle(command, CancellationToken.None);

        Assert.NotNull(moradorCapturado);
        Assert.Equal(dataEntrada.Year, moradorCapturado.DataEntrada.Year);
        Assert.Equal(dataEntrada.Month, moradorCapturado.DataEntrada.Month);
        Assert.Equal(dataEntrada.Day, moradorCapturado.DataEntrada.Day);
        Assert.Equal(DateTime.Now.Year, moradorCapturado.DataInclusao.Year);
    }
}