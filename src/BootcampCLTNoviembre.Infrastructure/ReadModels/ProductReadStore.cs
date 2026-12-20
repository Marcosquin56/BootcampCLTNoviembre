using BootcampCLTNoviembre.Application.Abstractions.Data;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Application.Products;
using BootcampCLTNoviembre.Domain.Products;
using BootcampCLTNoviembre.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BootcampCLTNoviembre.Infrastructure.ReadModels;

// Consultas de solo lectura: sin seguimiento de cambios y proyectando a la respuesta.
internal sealed class ProductReadStore(AppDbContext db) : IProductReadStore
{
    public Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<ProductResponse>> GetPagedAsync(string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = Product.NormalizeName(search);
            query = query.Where(p => p.NormalizedName.Contains(normalized));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductResponse(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductResponse>(items, page, pageSize, total);
    }
}
