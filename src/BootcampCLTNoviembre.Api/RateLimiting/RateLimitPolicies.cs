using System.Threading.RateLimiting;
using BootcampCLTNoviembre.Api.ExceptionHandling;

namespace BootcampCLTNoviembre.Api.RateLimiting;

public static class RateLimitPolicies
{
    public const string Reads = "reads";
    public const string Writes = "writes";

    // Límite por IP con ventana fija. Los valores se cambian con variables de entorno.
    public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var reads = configuration.GetValue("RATE_LIMIT_READS", 100);
        var writes = configuration.GetValue("RATE_LIMIT_WRITES", 30);
        var window = TimeSpan.FromSeconds(configuration.GetValue("RATE_LIMIT_WINDOW_SECONDS", 60));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Reads, context => PerIp(context, reads, window));
            options.AddPolicy(Writes, context => PerIp(context, writes, window));
            options.OnRejected = async (rejection, cancellationToken) =>
            {
                rejection.HttpContext.Response.Headers.RetryAfter = ((int)window.TotalSeconds).ToString();
                await rejection.HttpContext.WriteProblemAsync(StatusCodes.Status429TooManyRequests,
                    "Demasiadas solicitudes", "Se superó el límite de solicitudes. Esperá antes de reintentar.");
            };
        });

        return services;
    }

    private static RateLimitPartition<string> PerIp(HttpContext context, int limit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window, QueueLimit = 0 });
}
