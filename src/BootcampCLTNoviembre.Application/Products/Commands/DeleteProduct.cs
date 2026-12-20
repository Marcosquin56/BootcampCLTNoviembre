using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Domain.Common;
using BootcampCLTNoviembre.Domain.Products;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BootcampCLTNoviembre.Application.Products.Commands;

public sealed record DeleteProductCommand(int Id) : ICommand<Unit>;

internal sealed class DeleteProductValidator : AbstractValidator<DeleteProductCommand>
{
    public DeleteProductValidator() =>
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("El id debe ser mayor que cero.");
}

internal sealed class DeleteProductHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    ILogger<DeleteProductHandler> logger) : IRequestHandler<DeleteProductCommand, Unit>
{
    public async Task<Unit> Handle(DeleteProductCommand command, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException($"No existe el producto {command.Id}.");

        repository.Remove(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Producto {ProductId} eliminado", command.Id);
        return Unit.Value;
    }
}
