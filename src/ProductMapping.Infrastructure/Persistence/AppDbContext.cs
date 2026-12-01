using Microsoft.EntityFrameworkCore;
using ProductMapping.Domain.Entities;

namespace ProductMapping.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<PosProduct> PosProducts => Set<PosProduct>();

    public DbSet<ProductMapping.Domain.Entities.ProductMapping>
        ProductMappings => Set<ProductMapping.Domain.Entities.ProductMapping>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración de PosProduct.
        modelBuilder.Entity<PosProduct>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(p => p.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(p => p.Price)
                .HasPrecision(18, 2);

            entity.Property(p => p.IsActive)
                .IsRequired();
        });

        // Configuración de ProductMapping.
        modelBuilder.Entity<ProductMapping.Domain.Entities.ProductMapping>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.StoreId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(m => m.ExternalItemId)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(m => m.PosProductId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(m => m.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(m => new
            {
                m.StoreId,
                m.Provider,
                m.ExternalItemId
            })
            .IsUnique();

            entity.HasOne(m => m.PosProduct)
                .WithMany()
                .HasForeignKey(m => m.PosProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}