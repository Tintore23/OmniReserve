using System.IO;
using System.Reflection;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.OpenApi;
using OmniReserve.Application;
using OmniReserve.Domain.Entities;
using OmniReserve.Domain.Exceptions;
using OmniReserve.Infrastructure;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateLogger();

try
{
    Log.Information("Iniciando la aplicación OmniReserve...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    // 1. Inyección de capas y servicios
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // 2. Configuración del Caché Distribuido con Redis
    var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection");

    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = "OmniReserve_";
    });

    // 3. Configuración del Rate Limiter (Políticas Global y de Autenticación)
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddFixedWindowLimiter("GlobalLimit", policyOptions =>
        {
            policyOptions.PermitLimit = 100;
            policyOptions.Window = TimeSpan.FromMinutes(1);
            policyOptions.QueueLimit = 0;
        });

        options.AddFixedWindowLimiter("AuthLimit", policyOptions =>
        {
            policyOptions.PermitLimit = 3;
            policyOptions.Window = TimeSpan.FromSeconds(30);
            policyOptions.QueueLimit = 0;
        });
    });

    // 4. Configuración de Health Checks (PostgreSQL y Redis)
    var pgConnectionString = builder.Configuration.GetConnectionString("OmniReserveDb");

    var healthChecksBuilder = builder.Services.AddHealthChecks()
        .AddNpgSql(
            pgConnectionString!,
            name: "postgres_db",
            tags: new[] { "db", "sql", "ready" });

    if (!string.IsNullOrWhiteSpace(redisConnectionString))
    {
        healthChecksBuilder.AddRedis(
            redisConnectionString,
            name: "redis_cache",
            tags: new[] { "cache", "redis", "ready" });
    }

    builder.Services.AddControllers();

    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSwaggerGen(options =>
    {
        var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header usando el esquema Bearer. \r\n\r\n Escribe 'Bearer' [espacio] y luego tu token.",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });

    var app = builder.Build();

    // 5. Middlewares y tubería HTTP
    app.UseMiddleware<OmniReserve.Api.Middlewares.GlobalExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();

    app.UseRateLimiter();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación crasheó al arrancar.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }