using System.Diagnostics;
using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace BootcampCLTNoviembre.Application.Behaviors;

internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var start = Stopwatch.GetTimestamp();

        var response = await next();

        logger.LogInformation("{Request} procesado en {ElapsedMs:0.0} ms",
            requestName, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        return response;
    }
}
