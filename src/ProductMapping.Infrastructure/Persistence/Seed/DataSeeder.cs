using Microsoft.EntityFrameworkCore;
using ProductMapping.Domain.Entities;
using ProductMapping.Domain.Enums;
using ProductMapping.Infrastructure.Persistence;

using ProductMappingEntity = ProductMapping.Domain.Entities.ProductMapping;

namespace ProductMapping.Infrastructure.Persistence.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        CancellationToken cancellationToken = default)
    {
        // Verificar si existen productos POS.
        if (!await context.PosProducts.AnyAsync(cancellationToken))
        {
            var products = new List<PosProduct>
            {
                new()
                {
                    Id = "P-100",
                    Name = "Hamburguesa clásica",
                    Price = 6.50m,
                    IsActive = true
                },
                new()
                {
                    Id = "P-101",
                    Name = "Papas medianas",
                    Price = 2.75m,
                    IsActive = true
                },
                new()
                {
                    Id = "P-102",
                    Name = "Refresco mediano",
                    Price = 1.95m,
                    IsActive = true
                },
                new()
                {
                    Id = "P-103",
                    Name = "Combo familiar",
                    Price = 18.00m,
                    IsActive = true
                },
                new()
                {
                    Id = "P-104",
                    Name = "Ensalada de temporada",
                    Price = 5.25m,
                    IsActive = false
                }
            };

            await context.PosProducts.AddRangeAsync(
                products,
                cancellationToken);

            await context.SaveChangesAsync(cancellationToken);
        }

        // Verificar si existe el mapeo inicial.
        var mappingExists = await context.ProductMappings.AnyAsync(
            mapping =>
                mapping.StoreId == "STORE-1" &&
                mapping.Provider == Provider.UberEats &&
                mapping.ExternalItemId == "UE-OLD-9",
            cancellationToken);

        if (!mappingExists)
        {
            var mapping = new ProductMappingEntity
            {
                StoreId = "STORE-1",
                Provider = Provider.UberEats,
                ExternalItemId = "UE-OLD-9",
                PosProductId = "P-104",
                CreatedAtUtc = DateTime.UtcNow
            };

            await context.ProductMappings.AddAsync(
                mapping,
                cancellationToken);

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}