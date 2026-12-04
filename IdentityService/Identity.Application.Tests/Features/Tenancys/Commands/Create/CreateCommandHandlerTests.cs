using Identity.Application.Features.Auth.Commands.Create;
using Identity.Application.Features.Tenancys.Commands.Create;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Moq;

namespace Identity.Application.Tests.Features.Tenancys.Commands.Create;

public class CreateCommandHandlerTests
{
    private readonly Mock<ITenancyRepository> _repoMock;
    private readonly Mock<IMensageriaService> _mensageriaMock;
    private readonly Mock<ISmtpPasswordProtector> _passwordProtectorMock;
    private readonly Mock<ILogger<CreateCommandHandlerTenancy>> _loggerMock;
    private readonly CreateCommandHandlerTenancy _handler;
    private Tenancy? _persistedTenancy;

    public CreateCommandHandlerTests()
    {
        _repoMock = new Mock<ITenancyRepository>();
        _mensageriaMock = new Mock<IMensageriaService>();
        _passwordProtectorMock = new Mock<ISmtpPasswordProtector>();
        _passwordProtectorMock.Setup(protector => protector.Protect(It.IsAny<string>())).Returns("protected-password");
        _loggerMock = new Mock<ILogger<CreateCommandHandlerTenancy>>();

        _handler = new CreateCommandHandlerTenancy(_repoMock.Object, _passwordProtectorMock.Object, _mensageriaMock.Object, _loggerMock.Object);

        _repoMock.Setup(repo => repo.CreateAsync(It.IsAny<Tenancy>(), It.IsAny<CancellationToken>()))
            .Callback<Tenancy, CancellationToken>((tenancy, token) =>
            {
                tenancy.Id = 101;
                _persistedTenancy = tenancy;
            })
            .Returns(Task.CompletedTask);

        _repoMock.Setup(repo => repo.ExisteCnpjAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
    }

    [Fact]
    public async Task Handle_ComandoValido_DeveChamarCreateAsyncERetornarSucessoDto()
    {
        // Arrange
        EnvioEmailRequest? emailPublicado = null;
        _mensageriaMock
            .Setup(service => service.PublicarMensagemAsync(
                It.IsAny<EnvioEmailRequest>(), It.IsAny<Tenancy>(), It.IsAny<CancellationToken>()))
            .Callback<EnvioEmailRequest, Tenancy, CancellationToken>((request, _, _) => emailPublicado = request)
            .Returns(Task.CompletedTask);

        long idGerado = 101;
        CreateCommandTenancy command = new()
        {
            RazaoSocial = "Razão Social Atualizada",
            Fantasia = "Fantasia Atualizada",
            Cnpj = "44764428000186",
            TipoDeCondominio = (TipoDeTenancy)1,
            Nome = "Responsável Atualizado",
            Celular = "(11) 99999-9999",
            Telefone = "(11) 3333-3333",
            Email = "emailadmin@gmail.com",
            SmtpPassword = "SenhaForte123!",
            SmtpHost = "smtp.exemplo.com",
            SmtpPort = 587,
            Cep = "01234-567",
            Uf = "SP",
            Cidade = "São Paulo",
            Endereco = "Rua Exemplo, 123",
            Bairro = "Pq Amazônia",
            Complemento = "Complemento",
            DataInclusao = DateTime.Now,
            NomeRemetente = "Operador"
        };

        // Act
        var resultado = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Dados);
        Assert.Equal(idGerado, resultado.Dados.Id);
        Assert.Equal(command.RazaoSocial, resultado.Dados.RazaoSocial);
        var persistedTenancy = Assert.IsType<Tenancy>(_persistedTenancy);
        Assert.Equal("11999999999", persistedTenancy.Celular);
        Assert.Equal("1133333333", persistedTenancy.Telefone);
        Assert.Equal("01234567", persistedTenancy.Cep);
        Assert.NotNull(emailPublicado);
        Assert.Equal("TenancyCriada", emailPublicado.EventType);
        Assert.Equal(command.RazaoSocial, emailPublicado.Payload?["nome"]?.ToString());
        Assert.Equal("Operador", emailPublicado.Payload?["nomeRemetente"]?.ToString());
        Assert.Null(emailPublicado.Corpo);

        // Verificação do Repositório (Corrigido com o CancellationToken)
        _repoMock.Verify(repo => repo.CreateAsync(
            It.Is<Tenancy>(i => i.RazaoSocial == command.RazaoSocial && i.Cnpj == command.Cnpj),
            It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }
}