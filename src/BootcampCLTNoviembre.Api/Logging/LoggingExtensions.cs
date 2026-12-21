using Serilog;
using Serilog.Events;

namespace BootcampCLTNoviembre.Api.Logging;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddSerilogLogging(this WebApplicationBuilder builder)
    {
        var seqUrl = builder.Configuration["SEQ_SERVER_URL"];

        builder.Services.AddSerilog(config =>
        {
            config
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Fatal)
                .MinimumLevel.Override("Microsoft.Extensions.Diagnostics.HealthChecks", LogEventLevel.Fatal)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Application", "BootcampCLTNoviembre.Api")
                .WriteTo.Console();

            if (!string.IsNullOrWhiteSpace(seqUrl))
                config.WriteTo.Seq(seqUrl, apiKey: builder.Configuration["SEQ_API_KEY"]);
        });

        return builder;
    }

    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondió {StatusCode} en {Elapsed:0.0} ms";
            options.GetLevel = (context, _, exception) =>
            {
                var status = context.Response.StatusCode;
                if (exception is not null || status >= 500) return LogEventLevel.Error;
                if (status >= 400) return LogEventLevel.Warning;
                return context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose : LogEventLevel.Information;
            };
            options.EnrichDiagnosticContext = (diagnostic, context) =>
            {
                diagnostic.Set("ClientIp", context.Connection.RemoteIpAddress?.ToString());
                diagnostic.Set("TraceId", context.TraceIdentifier);
            };
        });
}
