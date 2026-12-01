using Identity.Application.Features.Tenancys.Commands.ValidatorBase;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Tenancys.Commands.Update;

public class UpdateCommandValidatorTenancy : CommandValidatorBaseTenancy<UpdateCommandTenancy>
{
    public UpdateCommandValidatorTenancy(ITenancyRepository repository)
    {
        ConfigureCommonRules(repository);
    }
}