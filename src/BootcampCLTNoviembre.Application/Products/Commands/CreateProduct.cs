using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Domain.Common;
using BootcampCLTNoviembre.Domain.Products;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BootcampCLTNoviembre.Application.Products.Commands;

public sealed record CreateProductCommand(string Name, string? Description, decimal Price, int Stock)
    : ICommand<ProductResponse>, IProductData;

internal sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator() => Include(new ProductDataValidator());
}

internal sealed class CreateProductHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<CreateProductHandler> logger) : IRequestHandler<CreateProductCommand, ProductResponse>
{
    public async Task<ProductResponse> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        if (await repository.NameExistsAsync(Product.NormalizeName(command.Name), null, cancellationToken))
            throw new ConflictException("Ya existe un producto con ese nombre.");

        var product = Product.Create(command.Name, command.Description, command.Price, command.Stock,
            clock.GetUtcNow().UtcDateTime);

        repository.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Producto {ProductId} creado con stock {Stock}", product.Id, product.Stock);
        return ProductResponse.FromEntity(product);
    }
}
