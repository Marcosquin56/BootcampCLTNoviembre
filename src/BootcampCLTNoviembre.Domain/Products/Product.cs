using BootcampCLTNoviembre.Domain.Common;

namespace BootcampCLTNoviembre.Domain.Products;

public sealed class Product
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 500;

    private Product() { }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // Nombre en mayúsculas y sin espacios en los extremos. Tiene índice único,
    // así "Mesa" y " mesa " cuentan como el mismo producto.
    public string NormalizedName { get; private set; } = string.Empty;

    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public static Product Create(string name, string? description, decimal price, int stock, DateTime now)
    {
        var product = new Product { CreatedAt = now };
        product.SetData(name, description, price, stock);
        return product;
    }

    public void Update(string name, string? description, decimal price, int stock, DateTime now)
    {
        SetData(name, description, price, stock);
        UpdatedAt = now;
    }

    public static string NormalizeName(string name) => name.Trim().ToUpperInvariant();

    private void SetData(string name, string? description, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("El nombre es obligatorio.");
        if (name.Trim().Length > NameMaxLength)
            throw new DomainException($"El nombre admite hasta {NameMaxLength} caracteres.");
        if (description?.Length > DescriptionMaxLength)
            throw new DomainException($"La descripción admite hasta {DescriptionMaxLength} caracteres.");
        if (price < 0)
            throw new DomainException("El precio no puede ser negativo.");
        if (stock < 0)
            throw new DomainException("El stock no puede ser negativo.");

        Name = name.Trim();
        NormalizedName = NormalizeName(name);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Price = price;
        Stock = stock;
    }
}
