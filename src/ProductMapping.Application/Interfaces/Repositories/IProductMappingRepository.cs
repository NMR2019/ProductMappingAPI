using ProductMapping.Domain.Enums;
using ProductMappingEntity = ProductMapping.Domain.Entities.ProductMapping;

namespace ProductMapping.Application.Interfaces.Repositories;

public interface IProductMappingRepository
{
    Task AddAsync(
        ProductMappingEntity mapping,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ProductMappingEntity mapping,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        ProductMappingEntity mapping,
        CancellationToken cancellationToken = default);

    Task<ProductMappingEntity?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ProductMappingEntity?> GetByExternalItemAsync(
        string storeId,
        Provider provider,
        string externalItemId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ProductMappingEntity> Items, int Total)> GetPagedAsync(
        string? storeId,
        Provider? provider,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductMappingEntity>> GetByExternalItemIdsAsync(
        string storeId,
        Provider provider,
        IReadOnlyCollection<string> externalItemIds,
        CancellationToken cancellationToken = default);
}