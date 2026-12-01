
using Microsoft.AspNetCore.Mvc;
using ProductMapping.Application.DTOs.ProductMappings;
using ProductMapping.Application.DTOs.Resolve;
using ProductMapping.Application.Services;

namespace ProductMapping.Api.Controllers;

[ApiController]
[Route("api/v1/product-mappings")]
public class ProductMappingsController : ControllerBase
{
    private readonly ProductMappingService _service;

    public ProductMappingsController(ProductMappingService service)
    {
        _service = service;
    }

    // POST: api/product-mappings
    [HttpPost]
    public async Task<ActionResult<ProductMappingResponse>> Create(
        [FromBody] CreateProductMappingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    // PUT: api/v1/product-mappings/{id}
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductMappingResponse>> Update(
        int id,
        [FromBody] CreateProductMappingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateAsync(
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    // DELETE: api/v1/product-mappings/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);

        return NoContent();
    }

    // GET: api/product-mappings/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductMappingResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);

        return Ok(result);
    }

    // GET: api/product-mappings?storeId=STORE-1&provider=UberEats&page=1&pageSize=10
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductMappingResponse>>> GetPaged(
        [FromQuery] string? storeId,
        [FromQuery] ProductMapping.Domain.Enums.Provider? provider,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(
            storeId,
            provider,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    // POST: api/product-mappings/resolve
    [HttpPost("resolve")]
    public async Task<ActionResult<ResolveOrderResponse>> ResolveOrder(
        [FromBody] ResolveOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ResolveOrderAsync(
            request,
            cancellationToken);

        return Ok(result);
    }
}
