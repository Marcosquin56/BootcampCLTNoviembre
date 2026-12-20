using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Domain.Common;
using BootcampCLTNoviembre.Domain.Products;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BootcampCLTNoviembre.Application.Products.Commands;

public sealed record UpdateProductCommand(int Id, string Name, string? Description, decimal Price, int Stock)
    : ICommand<ProductResponse>, IProductData;

internal sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("El id debe ser mayor que cero.");
        Include(new ProductDataValidator());
    }
}

internal sealed class UpdateProductHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<UpdateProductHandler> logger) : IRequestHandler<UpdateProductCommand, ProductResponse>
{
    public async Task<ProductResponse> Handle(UpdateProductCommand command, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException($"No existe el producto {command.Id}.");

        if (await repository.NameExistsAsync(Product.NormalizeName(command.Name), command.Id, cancellationToken))
            throw new ConflictException("Ya existe otro producto con ese nombre.");

        product.Update(command.Name, command.Description, command.Price, command.Stock,
            clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Producto {ProductId} actualizado", product.Id);
        return ProductResponse.FromEntity(product);
    }
}
