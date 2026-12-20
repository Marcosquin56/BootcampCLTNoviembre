using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Application.Products;

namespace BootcampCLTNoviembre.Application.Abstractions.Data;

// Lado de lectura: devuelve directamente las respuestas, sin cargar entidades.
public interface IProductReadStore
{
    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<ProductResponse>> GetPagedAsync(string? search, int page, int pageSize,
        CancellationToken cancellationToken);
}
