
using ProductMapping.Domain.Enums;

namespace ProductMapping.Domain.Entities;

public class ProductMapping
{
    public int Id { get; set; }

    public string StoreId { get; set; } = string.Empty;

    public Provider Provider { get; set; }

    public string ExternalItemId { get; set; } = string.Empty;

    public string PosProductId { get; set; } = string.Empty;

    public PosProduct? PosProduct { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
