using BootcampCLTNoviembre.Domain.Products;
using FluentValidation;

namespace BootcampCLTNoviembre.Application.Products;

// Datos que tienen en común crear y actualizar un producto.
public interface IProductData
{
    string Name { get; }
    string? Description { get; }
    decimal Price { get; }
    int Stock { get; }
}

// Reglas de formato. Los valores negativos los rechaza el dominio como regla de negocio (422).
internal sealed class ProductDataValidator : AbstractValidator<IProductData>
{
    public ProductDataValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Product.NameMaxLength)
            .WithMessage($"El nombre admite hasta {Product.NameMaxLength} caracteres.");

        RuleFor(x => x.Description)
            .MaximumLength(Product.DescriptionMaxLength)
            .WithMessage($"La descripción admite hasta {Product.DescriptionMaxLength} caracteres.");

        RuleFor(x => x.Price)
            .PrecisionScale(18, 2, true)
            .WithMessage("El precio admite como máximo dos decimales.");
    }
}
