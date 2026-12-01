
using ProductMapping.Application.DTOs.ProductMappings;
using ProductMapping.Application.Exceptions;
using ProductMapping.Application.Interfaces.Repositories;
using ProductMappingEntity = ProductMapping.Domain.Entities.ProductMapping;
using ProductMapping.Application.DTOs.Resolve;
using ProductMapping.Domain.Enums;

namespace ProductMapping.Application.Services;

public class ProductMappingService
{
    private readonly IProductMappingRepository _mappingRepository;
    private readonly IPosProductRepository _posProductRepository;

    public ProductMappingService(
        IProductMappingRepository mappingRepository,
        IPosProductRepository posProductRepository)
    {
        _mappingRepository = mappingRepository;
        _posProductRepository = posProductRepository;
    }

    public async Task<ProductMappingResponse> CreateAsync(
        CreateProductMappingRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Buscar el producto POS.
        var posProduct = await _posProductRepository.GetByIdAsync(
            request.PosProductId,
            cancellationToken);

        // 2. Validar que el producto exista.
        if (posProduct is null)
        {
            throw new PosProductNotFoundException(
                $"POS product {request.PosProductId} was not found.");
        }

        // 3. Validar que el producto esté activo.
        if (!posProduct.IsActive)
        {
            throw new PosProductInactiveException(
                $"POS product {request.PosProductId} is inactive.");
        }

        // 4. Verificar si el mapeo ya existe.
        var existingMapping = await _mappingRepository.GetByExternalItemAsync(
            request.StoreId,
            request.Provider,
            request.ExternalItemId,
            cancellationToken);

        if (existingMapping is not null)
        {
            throw new ConflictException(
                "A mapping already exists for this store, provider and external item.");
        }

        // 5. Crear la entidad.
        var mapping = new ProductMappingEntity
        {
            StoreId = request.StoreId,
            Provider = request.Provider,
            ExternalItemId = request.ExternalItemId,
            PosProductId = request.PosProductId,
            CreatedAtUtc = DateTime.UtcNow
        };

        // 6. Guardar el mapeo.
        await _mappingRepository.AddAsync(
            mapping,
            cancellationToken);

        // 7. Preparar la respuesta.
        return new ProductMappingResponse
        {
            Id = mapping.Id,
            StoreId = mapping.StoreId,
            Provider = mapping.Provider,
            ExternalItemId = mapping.ExternalItemId,
            PosProductId = mapping.PosProductId,
            CreatedAtUtc = mapping.CreatedAtUtc
        };
    }

    public async Task<ProductMappingResponse> UpdateAsync(
    int id,
    CreateProductMappingRequest request,
    CancellationToken cancellationToken = default)
    {
        // 1. Buscar el mapeo que queremos actualizar.
        var mapping = await _mappingRepository.GetByIdAsync(
            id,
            cancellationToken);

        // 2. Validar que el mapeo exista.
        if (mapping is null)
        {
            throw new NotFoundException(
                $"Product mapping with ID {id} was not found.");
        }

        // 3. Buscar el producto POS.
        var posProduct = await _posProductRepository.GetByIdAsync(
            request.PosProductId,
            cancellationToken);

        // 4. Validar que el producto POS exista.
        if (posProduct is null)
        {
            throw new PosProductNotFoundException(
                $"POS product {request.PosProductId} was not found.");
        }

        // 5. Validar que el producto POS esté activo.
        if (!posProduct.IsActive)
        {
            throw new PosProductInactiveException(
                $"POS product {request.PosProductId} is inactive.");
        }

        // 6. Verificar que la nueva combinación no pertenezca
        // a otro mapeo.
        var existingMapping = await _mappingRepository.GetByExternalItemAsync(
            request.StoreId,
            request.Provider,
            request.ExternalItemId,
            cancellationToken);

        if (existingMapping is not null && existingMapping.Id != id)
        {
            throw new ConflictException(
                "A mapping already exists for this store, provider and external item.");
        }

        // 7. Actualizar los datos del mapeo.
        mapping.StoreId = request.StoreId;
        mapping.Provider = request.Provider;
        mapping.ExternalItemId = request.ExternalItemId;
        mapping.PosProductId = request.PosProductId;

        // 8. Guardar los cambios.
        await _mappingRepository.UpdateAsync(
            mapping,
            cancellationToken);

        // 9. Retornar la respuesta.
        return new ProductMappingResponse
        {
            Id = mapping.Id,
            StoreId = mapping.StoreId,
            Provider = mapping.Provider,
            ExternalItemId = mapping.ExternalItemId,
            PosProductId = mapping.PosProductId,
            CreatedAtUtc = mapping.CreatedAtUtc
        };
    }

    public async Task DeleteAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        // 1. Buscar el mapeo.
        var mapping = await _mappingRepository.GetByIdAsync(
            id,
            cancellationToken);

        // 2. Validar que exista.
        if (mapping is null)
        {
            throw new NotFoundException(
                $"Product mapping with ID {id} was not found.");
        }

        // 3. Eliminar el mapeo.
        await _mappingRepository.DeleteAsync(
            mapping,
            cancellationToken);
    }
    public async Task<ProductMappingResponse> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var mapping = await _mappingRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (mapping is null)
        {
            throw new NotFoundException(
                $"Product mapping with ID {id} was not found.");
        }

        return new ProductMappingResponse
        {
            Id = mapping.Id,
            StoreId = mapping.StoreId,
            Provider = mapping.Provider,
            ExternalItemId = mapping.ExternalItemId,
            PosProductId = mapping.PosProductId,
            CreatedAtUtc = mapping.CreatedAtUtc
        };
    }


    public async Task<PagedResult<ProductMappingResponse>> GetPagedAsync(
        string? storeId,
        ProductMapping.Domain.Enums.Provider? provider,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new ArgumentException("Page must be greater than zero.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentException(
                "Page size must be between 1 and 100.");
        }

        var result = await _mappingRepository.GetPagedAsync(
            storeId,
            provider,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<ProductMappingResponse>
        {
            Total = result.Total,
            Items = result.Items.Select(mapping => new ProductMappingResponse
            {
                Id = mapping.Id,
                StoreId = mapping.StoreId,
                Provider = mapping.Provider,
                ExternalItemId = mapping.ExternalItemId,
                PosProductId = mapping.PosProductId,
                CreatedAtUtc = mapping.CreatedAtUtc
            }).ToList()
        };
    }

    public async Task<ResolveOrderResponse> ResolveOrderAsync(
    ResolveOrderRequest request,
    CancellationToken cancellationToken = default)
    {
        // 1. Obtener los mapeos de los productos externos.
        var mappings = await _mappingRepository.GetByExternalItemIdsAsync(
            request.StoreId,
            request.Provider,
            request.ExternalItemIds,
            cancellationToken);

        // 2. Crear la respuesta.
        var response = new ResolveOrderResponse();

        // 3. Recorrer cada producto recibido en la orden.
        foreach (var externalItemId in request.ExternalItemIds)
        {
            // Buscar el mapeo correspondiente.
            var mapping = mappings.FirstOrDefault(
                x => x.ExternalItemId == externalItemId);

            // 4. Si no existe un mapeo.
            if (mapping is null)
            {
                response.Missing.Add(new MissingProductDto
                {
                    ExternalItemId = externalItemId,
                    Reason = "NOT_MAPPED"
                });

                continue;
            }

            // 5. Si el producto POS no existe o está inactivo.
            if (mapping.PosProduct is null || !mapping.PosProduct.IsActive)
            {
                response.Missing.Add(new MissingProductDto
                {
                    ExternalItemId = externalItemId,
                    Reason = "POS_PRODUCT_INACTIVE"
                });

                continue;
            }

            // 6. Si el producto está activo, agregarlo a Resolved.
            response.Resolved.Add(new ResolvedProductDto
            {
                ExternalItemId = mapping.ExternalItemId,
                PosProductId = mapping.PosProductId,
                Name = mapping.PosProduct.Name,
                Price = mapping.PosProduct.Price
            });
        }

        // 7. Retornar los resultados.
        return response;
    }

}


