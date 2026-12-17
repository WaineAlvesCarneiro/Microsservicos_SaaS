using CondominioSaaS.Domain.Entities;
using CondominioSaaS.Domain.Repositories;
using CondominioSaaS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CondominioSaaS.Infrastructure.Repositories;

public class ImovelRepository(ApplicationDbContext context) : IImovelRepository
{
    private readonly ApplicationDbContext _context = context;

    public async Task<IEnumerable<Imovel>> GetAllAsync(long? tenancyId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Imoveis.AsNoTracking();

        if (tenancyId.HasValue && tenancyId.Value != 0)
            query = query.Where(u => u.TenancyId == tenancyId.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<(IEnumerable<Imovel> items, int totalCount)> GetAllPagedAsync(
        int page, int pageSize, string? orderBy, string? direction,
        long? tenancyId, string? bloco, string? apartamento, CancellationToken cancellationToken = default)
    {
        var query = _context.Imoveis.AsQueryable();

        if (tenancyId.HasValue && tenancyId != 0)
            query = query.Where(u => u.TenancyId == tenancyId.Value);

        if (!string.IsNullOrWhiteSpace(bloco))
            query = query.Where(x => x.Bloco.Contains(bloco));

        if (!string.IsNullOrWhiteSpace(apartamento))
            query = query.Where(x => x.Apartamento.Contains(apartamento));

        query = ApplyOrdering(query, orderBy!, direction!);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    private IQueryable<Imovel> ApplyOrdering(IQueryable<Imovel> query, string orderBy, string direction)
    {
        direction = direction?.ToUpper() ?? "ASC";

        return (orderBy?.ToLower(), direction) switch
        {
            ("bloco", "ASC") => query.OrderBy(m => m.Bloco),
            ("bloco", "DESC") => query.OrderByDescending(m => m.Bloco),
            ("apartamento", "ASC") => query.OrderBy(m => m.Apartamento),
            ("apartamento", "DESC") => query.OrderByDescending(m => m.Apartamento),
            ("boxgaragem", "ASC") => query.OrderBy(m => m.BoxGaragem),
            ("boxgaragem", "DESC") => query.OrderByDescending(m => m.BoxGaragem),
            (_, "DESC") => query.OrderByDescending(m => m.Id),
            _ => query.OrderBy(m => m.Id)
        };
    }

    public async Task<Imovel?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Imoveis.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task CreateAsync(Imovel imovel, CancellationToken cancellationToken = default)
    {
        await _context.Set<Imovel>().AddAsync(imovel, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Imovel imovel, CancellationToken cancellationToken = default)
    {
        _context.Set<Imovel>().Update(imovel);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Imovel imovel, CancellationToken cancellationToken = default)
    {
        _context.Set<Imovel>().Remove(imovel);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExisteImovelVinculadoNaTenancyAsync(long userTenancyId, CancellationToken cancellationToken = default)
    {
        return await _context.Imoveis.AsNoTracking().AnyAsync(m => m.TenancyId == userTenancyId, cancellationToken);
    }
}
