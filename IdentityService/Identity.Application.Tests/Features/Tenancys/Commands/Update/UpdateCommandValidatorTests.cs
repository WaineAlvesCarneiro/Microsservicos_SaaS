using Identity.Application.Features.Tenancys.Commands.Update;
using Identity.Domain.Enums;
using Identity.Domain.Repositories;
using FluentValidation.TestHelper;
using Moq;

namespace Identity.Application.Tests.Features.Tenancys.Commands.Update;

public class UpdateCommandValidatorTests
{
    private readonly Mock<ITenancyRepository> _repoMock;
    private readonly UpdateCommandValidatorTenancy _validator;

    public UpdateCommandValidatorTests()
    {
        _repoMock = new Mock<ITenancyRepository>();
        _repoMock.Setup(repo => repo
            .ExisteCnpjAsync(It.IsAny<string>(), It.IsAny<long>(), default))
                 .ReturnsAsync(false);

        _validator = new UpdateCommandValidatorTenancy(_repoMock.Object);
    }

    private UpdateCommandTenancy GetValidCommand()
    {
        return new()
        {
            Id = 1,
            RazaoSocial = "Razão Social",
            Fantasia = "Fantasia",
            Cnpj = "44764428000186",
            TipoDeCondominio = (TipoDeTenancy)1,
            Nome = "Responsável",
            Celular = "11999999999",
            Telefone = "1133333333",
            SmtpEmail = "email@gmail.com",
            SmtpPassword = "SenhaForte123!",
            SmtpHost = "smtp.exemplo.com",
            SmtpPort = 587,
            Cep = "74843140",
            Uf = "SP",
            Cidade = "São Paulo",
            Endereco = "Rua Exemplo, 123",
            Bairro = "Pq Amazônia",
            Complemento = "Complemento",
            DataInclusao = DateTime.Now
        };
    }

    [Fact]
    public async Task Validator_ComandoValido_DevePassarSemErros()
    {
        // Arrange
        UpdateCommandTenancy command = GetValidCommand();

        // Act
        var resultado = await _validator.TestValidateAsync(command, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_RazaoSocialVazia_DeveFalharComMensagemCorreta()
    {
        // Arrange
        string mensagemEsperada = "Razão Social é obrigatória";
        UpdateCommandTenancy command = GetValidCommand();
        command.RazaoSocial = "";

        // Act
        var resultado = await _validator.TestValidateAsync(command, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldHaveValidationErrorFor(c => c.RazaoSocial)
                 .WithErrorMessage(mensagemEsperada);
    }

    [Fact]
    public async Task Validator_CnpjJaExistente_DeveFalhar()
    {
        // Arrange
        UpdateCommandTenancy command = GetValidCommand();
        _repoMock.Setup(repo => repo.ExisteCnpjAsync(It.IsAny<string>(), command.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var resultado = await _validator.TestValidateAsync(command, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldHaveValidationErrorFor(c => c.Cnpj)
                 .WithErrorMessage("Este CNPJ já está cadastrado para outra tenancy.");
    }
}
