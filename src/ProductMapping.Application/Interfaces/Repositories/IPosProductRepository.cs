
using ProductMapping.Domain.Entities;

namespace ProductMapping.Application.Interfaces.Repositories;

public interface IPosProductRepository
{
    Task<PosProduct?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);
}
