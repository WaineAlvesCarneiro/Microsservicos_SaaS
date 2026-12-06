using Identity.Domain.Enums;
using Identity.Domain.Repositories;
using Identity.Domain.Utils;
using FluentValidation;

namespace Identity.Application.Features.Tenancys.Commands.ValidatorBase;

public abstract class CommandValidatorBaseTenancy<T> : AbstractValidator<T>
    where T : ICommandBaseTenancy
{
    protected void ConfigureCommonRules(ITenancyRepository repository)
    {
        RuleFor(p => p.RazaoSocial)
            .NotEmpty().WithMessage("Razão Social é obrigatória")
            .Length(3, 100).WithMessage("O campo Razão Social precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Fantasia)
            .NotEmpty().WithMessage("Fantasia é obrigatória")
            .Length(3, 100).WithMessage("O campo Fantasia precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Cnpj)
            .NotEmpty().WithMessage("Cnpj é obrigatório")
            .Must(CnpjValidator.IsValid).WithMessage("CNPJ informado é inválido")
            .MustAsync(async (command, cnpj, cancellation) =>
            {
                var cnpjLimpo = NumericInputNormalizer.KeepDigits(cnpj);
                var existe = await repository.ExisteCnpjAsync(cnpjLimpo, command.Id, cancellation);
                return !existe;
            }).WithMessage("Este CNPJ já está cadastrado para outra tenancy.");

        RuleFor(p => p.TipoDeCondominio)
            .Must(x => Enum.IsDefined(typeof(TipoDeTenancy), x))
            .WithMessage("Tipo de Condomínio inválido. Selecione uma opção válida.");

        RuleFor(p => p.Nome)
            .NotEmpty().WithMessage("Nome do Responsável é obrigatório")
            .Length(3, 100).WithMessage("O campo Nome do Responsável precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Celular)
            .NotEmpty().WithMessage("Celular é obrigatório")
            .Must(celular => NumericInputNormalizer.KeepDigits(celular).Length is >= 11 and <= 16)
            .WithMessage("O celular deve conter entre 11 e 16 números.");

        RuleFor(p => p.SmtpEmail)
            .NotEmpty().WithMessage("E-mail é obrigatório")
            .EmailAddress().WithMessage("Informe um e-mail válido")
            .Length(3, 100).WithMessage("O campo e-mail precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.SmtpHost)
            .NotEmpty().WithMessage("Host SMTP é obrigatório")
            .Length(3, 100).WithMessage("O host SMTP deve ter entre 3 e 100 caracteres");

        RuleFor(p => p.SmtpPort)
            .InclusiveBetween(1, 65535).WithMessage("A porta SMTP deve estar entre 1 e 65535");

        RuleFor(p => p.Cep)
            .NotEmpty().WithMessage("Cep é obrigatório")
            .Must(cep => NumericInputNormalizer.KeepDigits(cep).Length == 8)
            .WithMessage("O CEP deve conter 8 números.");

        RuleFor(p => p.Uf)
            .NotEmpty().WithMessage("Uf é obrigatório")
            .Length(2, 2).WithMessage("O campo Uf precisa ter 2 caracteres");

        RuleFor(p => p.Cidade)
            .NotEmpty().WithMessage("Cidade é obrigatória")
            .Length(3, 100).WithMessage("O campo Cidade precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Endereco)
            .NotEmpty().WithMessage("Endereço é obrigatório")
            .Length(3, 100).WithMessage("O campo Endereço precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Bairro)
            .NotEmpty().WithMessage("Bairro é obrigatório")
            .Length(3, 100).WithMessage("O campo Bairro precisa ter entre 3 e 100 caracteres");
    }
}