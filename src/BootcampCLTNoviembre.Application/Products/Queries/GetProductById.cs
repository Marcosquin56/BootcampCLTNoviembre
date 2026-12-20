using BootcampCLTNoviembre.Application.Abstractions.Data;
using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using FluentValidation;

namespace BootcampCLTNoviembre.Application.Products.Queries;

public sealed record GetProductByIdQuery(int Id) : IQuery<ProductResponse>;

internal sealed class GetProductByIdValidator : AbstractValidator<GetProductByIdQuery>
{
    public GetProductByIdValidator() =>
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("El id debe ser mayor que cero.");
}

internal sealed class GetProductByIdHandler(IProductReadStore readStore)
    : IRequestHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<ProductResponse> Handle(GetProductByIdQuery query, CancellationToken cancellationToken) =>
        await readStore.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException($"No existe el producto {query.Id}.");
}
