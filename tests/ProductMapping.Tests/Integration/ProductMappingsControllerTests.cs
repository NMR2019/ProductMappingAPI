
using System.Net;
using System.Net.Http.Json;
using Xunit.Abstractions;

namespace ProductMapping.Tests.Integration;

public class ProductMappingsControllerTests
    : IClassFixture<ProductMappingApiFactory>
{
    private readonly HttpClient _client;
    private readonly ITestOutputHelper _output;

    public ProductMappingsControllerTests(
    ProductMappingApiFactory factory,
    ITestOutputHelper output)
    {
        _client = factory.CreateClient();
        _output = output;
    }

    [Fact]
    public async Task Post_ShouldCreateMapping_WhenRequestIsValid()
    {
        LogTestStart(nameof(Post_ShouldCreateMapping_WhenRequestIsValid));

        // Arrange
        var request = new
        {
            storeId = "STORE-TEST",
            provider = "UberEats",
            externalItemId = "UE-TEST-001",
            posProductId = "P-100"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            request);

        LogHttpStatus("Crear mapping", response);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CreatedMappingResponse>();

        Assert.NotNull(result);
        Assert.True(result.Id > 0);
        Assert.Equal("STORE-TEST", result.StoreId);
        Assert.Equal("UberEats", result.Provider);
        Assert.Equal("UE-TEST-001", result.ExternalItemId);
        Assert.Equal("P-100", result.PosProductId);

        LogTestSuccess();
    }

    [Fact]
    public async Task Put_ShouldUpdateMapping_WhenRequestIsValid()
    {
        LogTestStart(nameof(Put_ShouldUpdateMapping_WhenRequestIsValid));
        // Arrange: crear un mapeo inicial.
        var createRequest = new
        {
            storeId = "STORE-PUT",
            provider = "UberEats",
            externalItemId = "UE-PUT-001",
            posProductId = "P-100"
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            createRequest);

        LogHttpStatus("Crear mapping y actualizar mapping", createResponse);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdMapping =
            await createResponse.Content.ReadFromJsonAsync<CreatedMappingResponse>();

        Assert.NotNull(createdMapping);

        var updateRequest = new
        {
            storeId = "STORE-PUT",
            provider = "DoorDash",
            externalItemId = "DD-PUT-001",
            posProductId = "P-101"
        };

        // Act: actualizar el mapeo.
        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/v1/product-mappings/{createdMapping.Id}",
            updateRequest);

        // Assert.
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updatedMapping =
            await updateResponse.Content.ReadFromJsonAsync<CreatedMappingResponse>();

        Assert.NotNull(updatedMapping);
        Assert.Equal(createdMapping.Id, updatedMapping.Id);
        Assert.Equal("STORE-PUT", updatedMapping.StoreId);
        Assert.Equal("DoorDash", updatedMapping.Provider);
        Assert.Equal("DD-PUT-001", updatedMapping.ExternalItemId);
        Assert.Equal("P-101", updatedMapping.PosProductId);

        LogTestSuccess();
    }

    [Fact]
    public async Task Delete_ShouldRemoveMapping_WhenMappingExists()
    {
        LogTestStart(nameof(Delete_ShouldRemoveMapping_WhenMappingExists));
        // Arrange: crear un mapeo.
        var createRequest = new
        {
            storeId = "STORE-DELETE",
            provider = "Grubhub",
            externalItemId = "GH-DELETE-001",
            posProductId = "P-100"
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            createRequest);

        LogHttpStatus("Crear mapping, eliminar mapping y consultar mapping", createResponse);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdMapping =
            await createResponse.Content.ReadFromJsonAsync<CreatedMappingResponse>();

        Assert.NotNull(createdMapping);

        // Act: eliminar el mapeo.
        var deleteResponse = await _client.DeleteAsync(
            $"/api/v1/product-mappings/{createdMapping.Id}");

        // Assert: verificar respuesta 204.
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Verificar que ya no existe.
        var getResponse = await _client.GetAsync(
            $"/api/v1/product-mappings/{createdMapping.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

        LogTestSuccess();
    }

    [Fact]
    public async Task Put_ShouldReturnNotFound_WhenMappingDoesNotExist()
    {
        LogTestStart(nameof(Put_ShouldReturnNotFound_WhenMappingDoesNotExist));
        // Arrange
        var request = new
        {
            storeId = "STORE-PUT-404",
            provider = "UberEats",
            externalItemId = "UE-PUT-404",
            posProductId = "P-100"
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            "/api/v1/product-mappings/99999",
            request);
        
        LogHttpStatus("Actualizar mapping", response);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        LogTestSuccess();
    }

    [Fact]
    public async Task Put_ShouldReturnConflict_WhenNewCombinationAlreadyExists()
    {
         LogTestStart(nameof(Put_ShouldReturnConflict_WhenNewCombinationAlreadyExists));
        // Arrange: crear el primer mapeo.
        var firstRequest = new
        {
            storeId = "STORE-PUT-DUP",
            provider = "UberEats",
            externalItemId = "UE-PUT-DUP-001",
            posProductId = "P-100"
        };

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            firstRequest);

        LogHttpStatus("Crear primer mapping, crear segundo mapping y actualizar mapping", firstResponse);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Crear el segundo mapeo.
        var secondRequest = new
        {
            storeId = "STORE-PUT-DUP",
            provider = "DoorDash",
            externalItemId = "DD-PUT-DUP-001",
            posProductId = "P-101"
        };

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            secondRequest);

        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        var secondMapping =
            await secondResponse.Content.ReadFromJsonAsync<CreatedMappingResponse>();

        Assert.NotNull(secondMapping);

        // Act: intentar asignarle al segundo la combinación del primero.
        var updateRequest = new
        {
            storeId = "STORE-PUT-DUP",
            provider = "UberEats",
            externalItemId = "UE-PUT-DUP-001",
            posProductId = "P-100"
        };

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/v1/product-mappings/{secondMapping.Id}",
            updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, updateResponse.StatusCode);

         LogTestSuccess();
    }

    [Fact]
    public async Task Delete_ShouldReturnNotFound_WhenMappingDoesNotExist()
    {
        LogTestStart(nameof(Delete_ShouldReturnNotFound_WhenMappingDoesNotExist));
        // Act
        var response = await _client.DeleteAsync(
            "/api/v1/product-mappings/99999");

        LogHttpStatus("Eliminar mapping", response);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        LogTestSuccess();
    }



    [Fact]
    public async Task Post_ShouldReturnCreatedAndConflict_WhenSameMappingIsRequestedInParallel()
    {
        var request = new
        {
            storeId = "STORE-RACE",
            provider = "UberEats",
            externalItemId = "UE-RACE-001",
            posProductId = "P-100"
        };

        _output.WriteLine("Iniciando dos solicitudes simultáneas...");

        var firstTask = _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            request);

        var secondTask = _client.PostAsJsonAsync(
            "/api/v1/product-mappings",
            request);

        var responses = await Task.WhenAll(firstTask, secondTask);

        var firstResponse = responses[0];
        var secondResponse = responses[1];

        _output.WriteLine("--------------------------------");
        _output.WriteLine("RESULTADO DE LAS SOLICITUDES");
        _output.WriteLine("--------------------------------");

        _output.WriteLine(
            $"Solicitud 1: HTTP {(int)firstResponse.StatusCode} - {firstResponse.StatusCode}");

        _output.WriteLine(
            $"Solicitud 2: HTTP {(int)secondResponse.StatusCode} - {secondResponse.StatusCode}");

        _output.WriteLine("--------------------------------");

        foreach (var response in responses)
        {
            var body = await response.Content.ReadAsStringAsync();
            _output.WriteLine($"Respuesta: {body}");
        }

        var statusCodes = responses
            .Select(response => response.StatusCode)
            .ToList();

        Assert.Single(
            statusCodes,
            statusCode => statusCode == HttpStatusCode.Created);

        Assert.Single(
            statusCodes,
            statusCode => statusCode == HttpStatusCode.Conflict);

        Assert.DoesNotContain(
            HttpStatusCode.InternalServerError,
            statusCodes);
    }

    private void LogTestStart(string testName)
    {
        _output.WriteLine("");
        _output.WriteLine("========================================");
        _output.WriteLine($"INICIANDO PRUEBA: {testName}");
        _output.WriteLine("========================================");
    }

    private void LogHttpStatus(
        string operation,
        HttpResponseMessage response)
    {
        _output.WriteLine(
            $"{operation}: HTTP {(int)response.StatusCode} - {response.StatusCode}");
    }

    private void LogTestSuccess()
    {
        _output.WriteLine("RESULTADO: PRUEBA SATISFACTORIA");
        _output.WriteLine("========================================");
    }

    private class CreatedMappingResponse
    {
        public int Id { get; set; }
        public string StoreId { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string ExternalItemId { get; set; } = string.Empty;
        public string PosProductId { get; set; } = string.Empty;
    }
}
