using BootcampCLTNoviembre.Application.Abstractions.Data;
using BootcampCLTNoviembre.Domain.Common;
using BootcampCLTNoviembre.Domain.Products;
using BootcampCLTNoviembre.Infrastructure.Persistence;
using BootcampCLTNoviembre.Infrastructure.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BootcampCLTNoviembre.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(BuildConnectionString(configuration)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductReadStore, ProductReadStore>();

        return services;
    }

    // La conexión se arma con variables de entorno. La clave nunca está en el código ni en appsettings.
    private static string BuildConnectionString(IConfiguration configuration) => new NpgsqlConnectionStringBuilder
    {
        Host = configuration["POSTGRES_HOST"] ?? "localhost",
        Port = int.Parse(configuration["POSTGRES_PORT"] ?? "5432"),
        Database = configuration["POSTGRES_DB"] ?? "products",
        Username = configuration["POSTGRES_USER"] ?? "postgres",
        Password = configuration["POSTGRES_PASSWORD"]
            ?? throw new InvalidOperationException("Falta la variable de entorno POSTGRES_PASSWORD."),
        Timeout = 5
    }.ConnectionString;

    // En Kubernetes la API puede arrancar antes que PostgreSQL: se reintenta en lugar de reiniciar el pod.
    public static async Task ApplyMigrationsAsync(this IServiceProvider services, int attempts = 10)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.MigrateAsync();
                return;
            }
            catch (NpgsqlException) when (attempt < attempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
