
using ProductMapping.Domain.Enums;

namespace ProductMapping.Application.DTOs.ProductMappings;

public class ProductMappingResponse
{
    public int Id { get; set; }

    public string StoreId { get; set; } = string.Empty;

    public Provider Provider { get; set; }

    public string ExternalItemId { get; set; } = string.Empty;

    public string PosProductId { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
