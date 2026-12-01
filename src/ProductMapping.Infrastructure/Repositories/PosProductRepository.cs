using Microsoft.EntityFrameworkCore;
using ProductMapping.Application.Interfaces.Repositories;
using ProductMapping.Domain.Entities;
using ProductMapping.Infrastructure.Persistence;

namespace ProductMapping.Infrastructure.Repositories;

public class PosProductRepository : IPosProductRepository
{
    private readonly AppDbContext _context;

    public PosProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PosProduct?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return await _context.PosProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                product => product.Id == id,
                cancellationToken);
    }
}