using BootcampCLTNoviembre.Api.RateLimiting;
using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Application.Products;
using BootcampCLTNoviembre.Application.Products.Commands;
using BootcampCLTNoviembre.Application.Products.Queries;
using Serilog;

namespace BootcampCLTNoviembre.Api.Endpoints;

public sealed record ProductRequest(string Name, string? Description, decimal Price, int Stock);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/products").WithTags("Products");

        group.MapGet("/", GetProducts)
            .WithName("GetProducts")
            .WithSummary("Lista productos con búsqueda por nombre y paginación")
            .RequireRateLimiting(RateLimitPolicies.Reads)
            .Produces<PagedResult<ProductResponse>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:int}", GetProductById)
            .WithName("GetProductById")
            .WithSummary("Obtiene un producto")
            .RequireRateLimiting(RateLimitPolicies.Reads)
            .Produces<ProductResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .WithSummary("Crea un producto")
            .RequireRateLimiting(RateLimitPolicies.Writes)
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:int}", UpdateProduct)
            .WithName("UpdateProduct")
            .WithSummary("Actualiza un producto")
            .RequireRateLimiting(RateLimitPolicies.Writes)
            .Produces<ProductResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{id:int}", DeleteProduct)
            .WithName("DeleteProduct")
            .WithSummary("Elimina un producto")
            .RequireRateLimiting(RateLimitPolicies.Writes)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Respuestas comunes a todas las operaciones.
        group.ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<IResult> GetProducts(ISender sender, CancellationToken ct,
        string? search = null, int page = 1, int pageSize = 10) =>
        TypedResults.Ok(await sender.Send(new GetProductsQuery(search, page, pageSize), ct));

    private static async Task<IResult> GetProductById(int id, ISender sender, IDiagnosticContext log,
        CancellationToken ct)
    {
        log.Set("ProductId", id);
        return TypedResults.Ok(await sender.Send(new GetProductByIdQuery(id), ct));
    }

    private static async Task<IResult> CreateProduct(ProductRequest request, ISender sender, IDiagnosticContext log,
        CancellationToken ct)
    {
        var product = await sender.Send(
            new CreateProductCommand(request.Name, request.Description, request.Price, request.Stock), ct);
        log.Set("ProductId", product.Id);
        return TypedResults.Created($"/api/v1/products/{product.Id}", product);
    }

    private static async Task<IResult> UpdateProduct(int id, ProductRequest request, ISender sender,
        IDiagnosticContext log, CancellationToken ct)
    {
        log.Set("ProductId", id);
        var product = await sender.Send(
            new UpdateProductCommand(id, request.Name, request.Description, request.Price, request.Stock), ct);
        return TypedResults.Ok(product);
    }

    private static async Task<IResult> DeleteProduct(int id, ISender sender, IDiagnosticContext log,
        CancellationToken ct)
    {
        log.Set("ProductId", id);
        await sender.Send(new DeleteProductCommand(id), ct);
        return TypedResults.NoContent();
    }
}
