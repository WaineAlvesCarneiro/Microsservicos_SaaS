using FluentValidation;

namespace CondominioSaaS.Application.Features.Imoveis.Commands.ValidatorBase;

public abstract class CommandValidatorBaseImovel<T> : AbstractValidator<T>
    where T : ICommandBaseImovel
{
    protected void ConfigureCommonRules()
    {
        RuleFor(p => p.Bloco)
            .NotEmpty().WithMessage("Bloco é obrigatório")
            .Length(1, 100).WithMessage("O campo Bloco precisa ter entre 1 e 100 caracteres");

        RuleFor(p => p.Apartamento)
            .NotEmpty().WithMessage("Apartamento é obrigatório")
            .Length(1, 100).WithMessage("O campo Apartamento precisa ter entre 1 e 100 caracteres");

        RuleFor(p => p.BoxGaragem)
            .NotEmpty().WithMessage("Box Garagem é obrigatório")
            .Length(1, 100).WithMessage("O campo Garagem precisa ter entre 1 e 100 caracteres");

        RuleFor(x => x.TenancyId)
            .GreaterThan(0).WithMessage("Tenancy é obrigatória...");
    }
}