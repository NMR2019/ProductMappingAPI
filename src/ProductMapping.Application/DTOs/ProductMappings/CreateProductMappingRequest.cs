
using System.ComponentModel.DataAnnotations;
using ProductMapping.Domain.Enums;

namespace ProductMapping.Application.DTOs.ProductMappings;

public class CreateProductMappingRequest
{
    [Required(ErrorMessage = "StoreId is required.")]
    [StringLength(50, MinimumLength = 1)]
    public string StoreId { get; set; } = string.Empty;

    [EnumDataType(typeof(Provider),
        ErrorMessage = "Provider must be UberEats, DoorDash or Grubhub.")]
    public Provider Provider { get; set; }

    [Required(ErrorMessage = "ExternalItemId is required.")]
    [StringLength(100, MinimumLength = 1,
        ErrorMessage = "ExternalItemId must not exceed 100 characters.")]
    public string ExternalItemId { get; set; } = string.Empty;

    [Required(ErrorMessage = "PosProductId is required.")]
    [StringLength(50, MinimumLength = 1)]
    public string PosProductId { get; set; } = string.Empty;
}
