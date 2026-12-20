using BootcampCLTNoviembre.Api.Endpoints;
using BootcampCLTNoviembre.Api.ExceptionHandling;
using BootcampCLTNoviembre.Api.Logging;
using BootcampCLTNoviembre.Api.RateLimiting;
using BootcampCLTNoviembre.Application;
using BootcampCLTNoviembre.Infrastructure;
using BootcampCLTNoviembre.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddSerilogLogging();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetailsWithTraceId();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddRateLimiting(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("postgres", tags: ["ready"]);

var app = builder.Build();

// En Docker y Kubernetes la base se crea o actualiza al arrancar.
if (app.Configuration.GetValue<bool>("APPLY_MIGRATIONS"))
    await app.Services.ApplyMigrationsAsync();

// El log de solicitudes va primero para registrar el código final que recibe el cliente.
app.UseRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.MapProductEndpoints();

app.Run();
