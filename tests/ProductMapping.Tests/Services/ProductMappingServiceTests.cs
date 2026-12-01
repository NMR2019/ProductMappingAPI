
using Moq;
using ProductMapping.Application.DTOs.ProductMappings;
using ProductMapping.Application.Interfaces.Repositories;
using ProductMapping.Application.Services;
using ProductMapping.Domain.Entities;
using ProductMapping.Domain.Enums;

using ProductMappingEntity = ProductMapping.Domain.Entities.ProductMapping;
using ProductMapping.Application.Exceptions;
using ProductMapping.Application.DTOs.Resolve;

namespace ProductMapping.Tests.Services;

public class ProductMappingServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateMapping_WhenProductIsActiveAndMappingDoesNotExist()
    {
        // Arrange: preparar los repositorios simulados.
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var posProduct = new PosProduct
        {
            Id = "P-100",
            Name = "Hamburguesa clásica",
            Price = 6.50m,
            IsActive = true
        };

        var request = new CreateProductMappingRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100"
        };

        posProductRepository
            .Setup(repository => repository.GetByIdAsync(
                "P-100",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(posProduct);

        mappingRepository
            .Setup(repository => repository.GetByExternalItemAsync(
                "STORE-1",
                Provider.UberEats,
                "UE-BURGER-001",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProductMappingEntity?)null);

        mappingRepository
            .Setup(repository => repository.AddAsync(
                It.IsAny<ProductMappingEntity>(),
                It.IsAny<CancellationToken>()))
            .Callback<ProductMappingEntity, CancellationToken>(
                (mapping, cancellationToken) => mapping.Id = 10)
            .Returns(Task.CompletedTask);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act: ejecutar el método que queremos probar.
        var result = await service.CreateAsync(request);

        // Assert: comprobar el resultado.
        Assert.Equal(10, result.Id);
        Assert.Equal("STORE-1", result.StoreId);
        Assert.Equal(Provider.UberEats, result.Provider);
        Assert.Equal("UE-BURGER-001", result.ExternalItemId);
        Assert.Equal("P-100", result.PosProductId);

        mappingRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ProductMappingEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Fact]
    public async Task CreateAsync_ShouldThrowNotFoundException_WhenPosProductDoesNotExist()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var request = new CreateProductMappingRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-INVALID-001",
            PosProductId = "P-999"
        };

        posProductRepository
            .Setup(repository => repository.GetByIdAsync(
                "P-999",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PosProduct?)null);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<PosProductNotFoundException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal(
            "POS product P-999 was not found.",
            exception.Message);

        mappingRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ProductMapping.Domain.Entities.ProductMapping>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowConflictException_WhenPosProductIsInactive()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var request = new CreateProductMappingRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-SALAD-NEW-001",
            PosProductId = "P-104"
        };

        var inactiveProduct = new PosProduct
        {
            Id = "P-104",
            Name = "Ensalada de temporada",
            Price = 5.25m,
            IsActive = false
        };

        posProductRepository
            .Setup(repository => repository.GetByIdAsync(
                "P-104",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(inactiveProduct);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<PosProductInactiveException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal(
            "POS product P-104 is inactive.",
            exception.Message);

        mappingRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ProductMappingEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowConflictException_WhenMappingAlreadyExists()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var request = new CreateProductMappingRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100"
        };

        var activeProduct = new PosProduct
        {
            Id = "P-100",
            Name = "Hamburguesa clásica",
            Price = 6.50m,
            IsActive = true
        };

        var existingMapping = new ProductMappingEntity
        {
            Id = 10,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100"
        };

        posProductRepository
            .Setup(repository => repository.GetByIdAsync(
                "P-100",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeProduct);

        mappingRepository
            .Setup(repository => repository.GetByExternalItemAsync(
                "STORE-1",
                Provider.UberEats,
                "UE-BURGER-001",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMapping);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<ConflictException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal(
            "A mapping already exists for this store, provider and external item.",
            exception.Message);

        mappingRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ProductMappingEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMapping_WhenMappingExists()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var createdAt = DateTime.UtcNow;

        var existingMapping = new ProductMappingEntity
        {
            Id = 10,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100",
            CreatedAtUtc = createdAt
        };

        mappingRepository
            .Setup(repository => repository.GetByIdAsync(
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMapping);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var result = await service.GetByIdAsync(10);

        // Assert
        Assert.Equal(10, result.Id);
        Assert.Equal("STORE-1", result.StoreId);
        Assert.Equal(Provider.UberEats, result.Provider);
        Assert.Equal("UE-BURGER-001", result.ExternalItemId);
        Assert.Equal("P-100", result.PosProductId);
        Assert.Equal(createdAt, result.CreatedAtUtc);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrowNotFoundException_WhenMappingDoesNotExist()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        mappingRepository
            .Setup(repository => repository.GetByIdAsync(
                999,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProductMappingEntity?)null);

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetByIdAsync(999));

        // Assert
        Assert.Equal(
            "Product mapping with ID 999 was not found.",
            exception.Message);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldReturnPagedMappings()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var mappings = new List<ProductMappingEntity>
    {
        new ProductMappingEntity
        {
            Id = 1,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100",
            CreatedAtUtc = DateTime.UtcNow
        },
        new ProductMappingEntity
        {
            Id = 2,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-FRIES-001",
            PosProductId = "P-101",
            CreatedAtUtc = DateTime.UtcNow
        }
    };

        mappingRepository
            .Setup(repository => repository.GetPagedAsync(
                "STORE-1",
                Provider.UberEats,
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((mappings, 2));

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var result = await service.GetPagedAsync(
            "STORE-1",
            Provider.UberEats,
            1,
            10);

        // Assert
        Assert.Equal(2, result.Total);
        Assert.Equal(2, result.Items.Count);

        Assert.Equal("UE-BURGER-001", result.Items[0].ExternalItemId);
        Assert.Equal("UE-FRIES-001", result.Items[1].ExternalItemId);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldThrowArgumentException_WhenPageIsLessThanOne()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetPagedAsync(
                "STORE-1",
                Provider.UberEats,
                0,
                10));

        // Assert
        Assert.Equal(
            "Page must be greater than zero.",
            exception.Message);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldThrowArgumentException_WhenPageSizeIsLessThanOne()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetPagedAsync(
                "STORE-1",
                Provider.UberEats,
                1,
                0));

        // Assert
        Assert.Equal(
            "Page size must be between 1 and 100.",
            exception.Message);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldThrowArgumentException_WhenPageSizeIsGreaterThan100()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetPagedAsync(
                "STORE-1",
                Provider.UberEats,
                1,
                101));

        // Assert
        Assert.Equal(
            "Page size must be between 1 and 100.",
            exception.Message);
    }

    [Fact]
    public async Task ResolveOrderAsync_ShouldResolveProduct_WhenMappingExistsAndPosProductIsActive()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var mapping = new ProductMappingEntity
        {
            Id = 1,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100",
            PosProduct = new PosProduct
            {
                Id = "P-100",
                Name = "Hamburguesa clásica",
                Price = 6.50m,
                IsActive = true
            }
        };

        var request = new ResolveOrderRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemIds = new List<string>
        {
            "UE-BURGER-001"
        }
        };

        mappingRepository
            .Setup(repository => repository.GetByExternalItemIdsAsync(
                "STORE-1",
                Provider.UberEats,
                It.Is<IReadOnlyCollection<string>>(ids =>
                    ids.Contains("UE-BURGER-001")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProductMappingEntity> { mapping });

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var result = await service.ResolveOrderAsync(request);

        // Assert
        Assert.Single(result.Resolved);
        Assert.Empty(result.Missing);

        Assert.Equal("UE-BURGER-001", result.Resolved[0].ExternalItemId);
        Assert.Equal("P-100", result.Resolved[0].PosProductId);
        Assert.Equal("Hamburguesa clásica", result.Resolved[0].Name);
        Assert.Equal(6.50m, result.Resolved[0].Price);
    }

    [Fact]
    public async Task ResolveOrderAsync_ShouldReturnNotMapped_WhenMappingDoesNotExist()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var request = new ResolveOrderRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemIds = new List<string>
        {
            "UE-UNKNOWN-999"
        }
        };

        mappingRepository
            .Setup(repository => repository.GetByExternalItemIdsAsync(
                "STORE-1",
                Provider.UberEats,
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProductMappingEntity>());

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var result = await service.ResolveOrderAsync(request);

        // Assert
        Assert.Empty(result.Resolved);
        Assert.Single(result.Missing);

        Assert.Equal("UE-UNKNOWN-999", result.Missing[0].ExternalItemId);
        Assert.Equal("NOT_MAPPED", result.Missing[0].Reason);
    }

    [Fact]
    public async Task ResolveOrderAsync_ShouldReturnPosProductInactive_WhenMappedProductIsInactive()
    {
        // Arrange
        var mappingRepository = new Mock<IProductMappingRepository>();
        var posProductRepository = new Mock<IPosProductRepository>();

        var mapping = new ProductMappingEntity
        {
            Id = 1,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-OLD-9",
            PosProductId = "P-104",
            PosProduct = new PosProduct
            {
                Id = "P-104",
                Name = "Ensalada de temporada",
                Price = 5.25m,
                IsActive = false
            }
        };

        var request = new ResolveOrderRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemIds = new List<string>
        {
            "UE-OLD-9"
        }
        };

        mappingRepository
            .Setup(repository => repository.GetByExternalItemIdsAsync(
                "STORE-1",
                Provider.UberEats,
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProductMappingEntity> { mapping });

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        // Act
        var result = await service.ResolveOrderAsync(request);

        // Assert
        Assert.Empty(result.Resolved);
        Assert.Single(result.Missing);

        Assert.Equal("UE-OLD-9", result.Missing[0].ExternalItemId);
        Assert.Equal("POS_PRODUCT_INACTIVE", result.Missing[0].Reason);
    }

    [Fact]
    public async Task ResolveOrderAsync_ShouldReturnPosProductInactive_WhenPosProductIsNull()
    {
        // Arrange
        var mapping = new ProductMappingEntity
        {
            Id = 1,
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemId = "UE-BURGER-001",
            PosProductId = "P-100",
            PosProduct = null
        };

        var mappingRepository = new Mock<IProductMappingRepository>();

        mappingRepository
            .Setup(x => x.GetByExternalItemIdsAsync(
                "STORE-1",
                Provider.UberEats,
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProductMappingEntity> { mapping });

        var posProductRepository = new Mock<IPosProductRepository>();

        var service = new ProductMappingService(
            mappingRepository.Object,
            posProductRepository.Object);

        var request = new ResolveOrderRequest
        {
            StoreId = "STORE-1",
            Provider = Provider.UberEats,
            ExternalItemIds = new List<string> { "UE-BURGER-001" }
        };

        // Act
        var result = await service.ResolveOrderAsync(request);

        // Assert
        Assert.Empty(result.Resolved);
        Assert.Single(result.Missing);
        Assert.Equal("UE-BURGER-001", result.Missing[0].ExternalItemId);
        Assert.Equal("POS_PRODUCT_INACTIVE", result.Missing[0].Reason);
    }
}
