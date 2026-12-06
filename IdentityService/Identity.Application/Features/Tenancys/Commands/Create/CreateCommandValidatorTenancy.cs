using FluentValidation;
using Identity.Application.Features.Tenancys.Commands.ValidatorBase;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Tenancys.Commands.Create;

public class CreateCommandValidatorTenancy : CommandValidatorBaseTenancy<CreateCommandTenancy>
{
    public CreateCommandValidatorTenancy(ITenancyRepository repository)
    {
        ConfigureCommonRules(repository);
        RuleFor(command => command.SmtpPassword)
            .NotEmpty().WithMessage("Senha de aplicativo SMTP é obrigatória.");
    }
}