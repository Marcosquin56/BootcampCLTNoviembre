using BootcampCLTNoviembre.Application.Abstractions.Data;
using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Domain.Products;
using FluentValidation;

namespace BootcampCLTNoviembre.Application.Products.Queries;

public sealed record GetProductsQuery(string? Search, int Page = 1, int PageSize = 10)
    : IQuery<PagedResult<ProductResponse>>;

internal sealed class GetProductsValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("La página empieza en 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
        RuleFor(x => x.Search).MaximumLength(Product.NameMaxLength)
            .WithMessage($"La búsqueda admite hasta {Product.NameMaxLength} caracteres.");
    }
}

internal sealed class GetProductsHandler(IProductReadStore readStore)
    : IRequestHandler<GetProductsQuery, PagedResult<ProductResponse>>
{
    public Task<PagedResult<ProductResponse>> Handle(GetProductsQuery query, CancellationToken cancellationToken) =>
        readStore.GetPagedAsync(query.Search, query.Page, query.PageSize, cancellationToken);
}
