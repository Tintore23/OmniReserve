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

var builder = WebApplication.CreateBuilder(args);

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
    // Establecer el código de estado HTTP cuando se excede el límite
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Política Global (100 peticiones por minuto)
    options.AddFixedWindowLimiter("GlobalLimit", policyOptions =>
    {
        policyOptions.PermitLimit = 100;
        policyOptions.Window = TimeSpan.FromMinutes(1);
        policyOptions.QueueLimit = 0;
    });

    // Política Restrictiva contra Fuerza Bruta (3 peticiones cada 30 segundos)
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

// 6. Habilitar el Middleware de Rate Limiter
// Colócalo antes de la autenticación y autorización para rechazar peticiones excesivas anticipadamente
app.UseRateLimiter();

app.UseAuthentication(); // 1. Lee, inspecciona y valida el JWT Bearer
app.UseAuthorization();  // 2. Valida los permisos/roles del usuario autenticado

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapControllers();

app.Run();

public partial class Program { }