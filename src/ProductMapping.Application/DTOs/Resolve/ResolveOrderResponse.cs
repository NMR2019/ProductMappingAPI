
namespace ProductMapping.Application.DTOs.Resolve;

public class ResolveOrderResponse
{
    public List<ResolvedProductDto> Resolved { get; set; } = [];

    public List<MissingProductDto> Missing { get; set; } = [];
}
