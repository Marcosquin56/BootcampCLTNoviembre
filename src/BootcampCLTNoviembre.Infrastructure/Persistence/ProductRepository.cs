using BootcampCLTNoviembre.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace BootcampCLTNoviembre.Infrastructure.Persistence;

internal sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> NameExistsAsync(string normalizedName, int? excludeId, CancellationToken cancellationToken) =>
        db.Products.AnyAsync(p => p.NormalizedName == normalizedName && p.Id != excludeId, cancellationToken);

    public void Add(Product product) => db.Products.Add(product);

    public void Remove(Product product) => db.Products.Remove(product);
}
