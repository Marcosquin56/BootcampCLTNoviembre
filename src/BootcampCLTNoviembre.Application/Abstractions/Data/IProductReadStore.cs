using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Application.Products;

namespace BootcampCLTNoviembre.Application.Abstractions.Data;

public interface IProductReadStore
{
    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<ProductResponse>> GetPagedAsync(string? search, int page, int pageSize,
        CancellationToken cancellationToken);
}
