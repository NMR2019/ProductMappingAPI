
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductMapping.Infrastructure.Persistence;

namespace ProductMapping.Tests.Integration;

public sealed class ProductMappingApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(
            Path.GetTempPath(),
            $"ProductMappingTests_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();

            var connectionString =
                new SqliteConnectionStringBuilder
                {
                    DataSource = _databasePath,
                    DefaultTimeout = 30
                }.ToString();

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(connectionString));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            try
            {
                if (File.Exists(_databasePath))
                {
                    File.Delete(_databasePath);
                }
            }
            catch (IOException)
            {
                // SQLite todavía mantiene el archivo en uso.
                // El archivo temporal podrá eliminarse posteriormente.
            }
        }
    }
}
