
using ProductMapping.Domain.Enums;

namespace ProductMapping.Application.DTOs.Resolve;

public class ResolveOrderRequest
{
    public string StoreId { get; set; } = string.Empty;

    public Provider Provider { get; set; }

    public List<string> ExternalItemIds { get; set; } = [];
}
