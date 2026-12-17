using CondominioSaaS.Domain.Entities;

namespace CondominioSaaS.Domain.Repositories;

public interface IImovelRepository
{
    Task<IEnumerable<Imovel>> GetAllAsync(long? tenancyId = null, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Imovel> items, int totalCount)> GetAllPagedAsync(
        int page, int pageSize, string? orderBy, string? direction,
        long? tenancyId, string? bloco, string? apartamento, CancellationToken cancellationToken = default);
    Task<Imovel?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task CreateAsync(Imovel imovel, CancellationToken cancellationToken = default);
    Task UpdateAsync(Imovel imovel, CancellationToken cancellationToken = default);
    Task DeleteAsync(Imovel imovel, CancellationToken cancellationToken = default);
    Task<bool> ExisteImovelVinculadoNaTenancyAsync(long tenancyId, CancellationToken cancellationToken = default);
}