using Microsoft.EntityFrameworkCore;
using ProductMapping.Application.Interfaces.Repositories;
using ProductMapping.Application.Services;
using ProductMapping.Infrastructure.Persistence;
using ProductMapping.Infrastructure.Repositories;
using ProductMapping.Infrastructure.Persistence.Seed;
using ProductMapping.Api.Middleware;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Controllers

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage);

            var message = string.Join(" ", errors);

            return new BadRequestObjectResult(new
            {
                errorCode = "VALIDATION_ERROR",
                message
            });
        };
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter(
                namingPolicy: null,
                allowIntegerValues: false));
    });


// Configuración de SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Registro de repositorios
builder.Services.AddScoped<IPosProductRepository, PosProductRepository>();
builder.Services.AddScoped<IProductMappingRepository, ProductMappingRepository>();

// Registro del servicio de aplicación
builder.Services.AddScoped<ProductMappingService>();

var app = builder.Build();

// Manejo global de excepciones.
app.UseMiddleware<ExceptionHandlingMiddleware>();
// Inicializar base de datos y cargar datos iniciales.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await context.Database.MigrateAsync();

    await DataSeeder.SeedAsync(context);
}

// Configuración del pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program { }