using CondominioSaaS.Application.DTOs;
using CondominioSaaS.Application.Features.Imoveis.Commands.Create;
using CondominioSaaS.Application.Features.Imoveis.Commands.Update;
using CondominioSaaS.Domain.Entities;

namespace CondominioSaaS.Application.Mappings;

public static class ImovelMappingExtensions
{
    public static Imovel ToEntity(this CreateCommandImovel request) => new()
    {
        Bloco = request.Bloco,
        Apartamento = request.Apartamento,
        BoxGaragem = request.BoxGaragem,
        TenancyId = request.TenancyId
    };

    public static void UpdateFromCommand(this Imovel imovel, UpdateCommandImovel request)
    {
        imovel.Bloco = request.Bloco;
        imovel.Apartamento = request.Apartamento;
        imovel.BoxGaragem = request.BoxGaragem;
    }

    public static ImovelDto ToDto(this Imovel dado) => new()
    {
        Id = dado.Id,
        Bloco = dado.Bloco,
        Apartamento = dado.Apartamento,
        BoxGaragem = dado.BoxGaragem,
        TenancyId = dado.TenancyId,
        TenancyDto = dado.Tenancy?.ToDto()
    };
}