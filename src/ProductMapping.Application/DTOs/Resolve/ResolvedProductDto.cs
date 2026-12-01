
namespace ProductMapping.Application.DTOs.Resolve;

public class ResolvedProductDto
{
    public string ExternalItemId { get; set; } = string.Empty;

    public string PosProductId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
