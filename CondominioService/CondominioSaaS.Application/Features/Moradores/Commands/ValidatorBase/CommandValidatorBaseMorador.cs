using FluentValidation;

namespace CondominioSaaS.Application.Features.Moradores.Commands.ValidatorBase;

public abstract class CommandValidatorBaseMorador<T> : AbstractValidator<T>
    where T : ICommandBaseMorador
{
    protected void ConfigureCommonRules()
    {
        RuleFor(p => p.Nome)
            .NotEmpty().WithMessage("Nome é obrigatório")
            .Length(3, 100).WithMessage("O campo Nome precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.Celular)
            .NotEmpty().WithMessage("Celular é obrigatório")
            .Length(11, 16).WithMessage("O campo Celular precisa ter entre 11 e 16 caracteres");

        RuleFor(p => p.Email)
            .NotEmpty().WithMessage("Email é obrigatório")
            .EmailAddress().WithMessage("Formato de e-mail inválido")
            .Length(3, 100).WithMessage("O campo e-mail precisa ter entre 3 e 100 caracteres");

        RuleFor(p => p.DataEntrada)
            .NotEmpty().WithMessage("Data de entrada é obrigatória")
            .LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Data de entrada não pode ser futura");

        RuleFor(p => p.ImovelId)
            .GreaterThan(0).WithMessage("Imóvel é obrigatório");

        RuleFor(x => x.TenancyId)
            .GreaterThan(0).WithMessage("Tenancy é obrigatória");
    }
}