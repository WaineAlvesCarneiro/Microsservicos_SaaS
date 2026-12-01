using Identity.Application.Features.Tenancys.Commands.ValidatorBase;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Tenancys.Commands.Create;

public class CreateCommandValidatorTenancy : CommandValidatorBaseTenancy<CreateCommandTenancy>
{
    public CreateCommandValidatorTenancy(ITenancyRepository repository)
    {
        ConfigureCommonRules(repository);
    }
}