using BootcampCLTNoviembre.Domain.Products;

namespace BootcampCLTNoviembre.Application.Products;

public sealed record ProductResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static ProductResponse FromEntity(Product product) => new(
        product.Id, product.Name, product.Description, product.Price, product.Stock,
        product.CreatedAt, product.UpdatedAt);
}
