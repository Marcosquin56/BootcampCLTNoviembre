namespace BootcampCLTNoviembre.Domain.Products;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string normalizedName, int? excludeId, CancellationToken cancellationToken);
    void Add(Product product);
    void Remove(Product product);
}
