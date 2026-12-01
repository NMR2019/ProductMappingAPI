
using Microsoft.EntityFrameworkCore;
using ProductMapping.Application.Interfaces.Repositories;
using ProductMapping.Domain.Enums;
using ProductMapping.Infrastructure.Persistence;
using ProductMappingEntity = ProductMapping.Domain.Entities.ProductMapping;
using Microsoft.Data.Sqlite;
using ProductMapping.Application.Exceptions;

namespace ProductMapping.Infrastructure.Repositories;

public class ProductMappingRepository : IProductMappingRepository
{
    private readonly AppDbContext _context;

    public ProductMappingRepository(AppDbContext context)
    {
        _context = context;
    }


    public async Task AddAsync(
        ProductMappingEntity mapping,
        CancellationToken cancellationToken = default)
    {
        await _context.ProductMappings.AddAsync(
            mapping,
            cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqliteException sqliteException &&
                  sqliteException.SqliteExtendedErrorCode == 2067)
        {
            throw new ConflictException(
                "A mapping already exists for this store, provider and external item.");
        }
    }

    public async Task UpdateAsync(
    ProductMappingEntity mapping,
    CancellationToken cancellationToken = default)
    {
        _context.ProductMappings.Update(mapping);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
    ProductMappingEntity mapping,
    CancellationToken cancellationToken = default)
    {
        _context.ProductMappings.Remove(mapping);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProductMappingEntity?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ProductMappings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                mapping => mapping.Id == id,
                cancellationToken);
    }

    public async Task<ProductMappingEntity?> GetByExternalItemAsync(
        string storeId,
        Provider provider,
        string externalItemId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ProductMappings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                mapping =>
                    mapping.StoreId == storeId &&
                    mapping.Provider == provider &&
                    mapping.ExternalItemId == externalItemId,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<ProductMappingEntity> Items, int Total)>
        GetPagedAsync(
            string? storeId,
            Provider? provider,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var query = _context.ProductMappings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(storeId))
        {
            query = query.Where(mapping => mapping.StoreId == storeId);
        }

        if (provider.HasValue)
        {
            query = query.Where(
                mapping => mapping.Provider == provider.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(mapping => mapping.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<IReadOnlyList<ProductMappingEntity>>
        GetByExternalItemIdsAsync(
            string storeId,
            Provider provider,
            IReadOnlyCollection<string> externalItemIds,
            CancellationToken cancellationToken = default)
    {
        if (externalItemIds.Count == 0)
        {
            return [];
        }

        return await _context.ProductMappings
            .AsNoTracking()
            .Include(mapping => mapping.PosProduct)
            .Where(mapping =>
                mapping.StoreId == storeId &&
                mapping.Provider == provider &&
                externalItemIds.Contains(mapping.ExternalItemId))
            .ToListAsync(cancellationToken);
    }
}
