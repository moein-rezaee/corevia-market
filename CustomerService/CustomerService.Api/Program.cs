using System.Text;
using ConfigCenterExtension;
using ConfigLoaderExtension;
using CustomerService.Application;
using CustomerService.Infrastructure;
using CustomerService.Application.Common.Behaviors;
using ApplicationAssemblyMarker = CustomerService.Application.AssemblyMarker;
using InfrastructureAssemblyMarker = CustomerService.Infrastructure.AssemblyMarker;
using DataSyncExtension;
using ErrorHandling;
using FluentValidation;
using FluentValidation.AspNetCore;
using HttpClientRestExtension;
using Logging;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Hosting;
using SecretStoreExtension;
using ServiceDiscoveryExtension;
using SwaggerExtension;
using CacheExtension;
using JwtSecurityExtension;

RuntimeEnvironmentFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();

builder.AddLoggingExtension();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ApplicationAssemblyMarker).Assembly);
});

builder.Services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
builder.Services.AddErrorHandling();

// Centralized runtime configuration and secret abstractions
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    static bool HasAnyScope(AuthorizationHandlerContext ctx, params string[] expectedScopes)
    {
        var expected = new HashSet<string>(expectedScopes, StringComparer.OrdinalIgnoreCase);

        return ctx.User
            .FindAll("scope")
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Any(scope => expected.Contains(scope));
    }

    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireClaim("role", "SuperAdmin"));

    // Policy for endpoints accessible by SuperAdmin OR M2M services with customer.read scope
    options.AddPolicy("CustomerReadAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (ctx.User.HasClaim("role", "SuperAdmin"))
            {
                return true;
            }

            return HasAnyScope(ctx, "customer.read");
        }));

    options.AddPolicy("CustomerSelf", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (ctx.User.HasClaim("role", "SuperAdmin"))
            {
                return true;
            }

            return HasAnyScope(ctx, "customer.self");
        }));

    // Policy for endpoints accessible by SuperAdmin OR M2M services with customer.write scope
    options.AddPolicy("CustomerWriteAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (ctx.User.HasClaim("role", "SuperAdmin"))
            {
                return true;
            }

            return HasAnyScope(
                ctx,
                "customer.write",
                "customer.read");
        }));
});

builder.Services.AddHttpClientRestExtension(builder.Configuration);
builder.Services.AddCacheExtension(builder.Configuration);

// Only add DataSync extension if using SepidarRest provider
var providerType = builder.Configuration["ServiceProvider:DefaultProvider"] ?? "SepidarRest";
if (providerType.Equals("SepidarRest", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddDataSyncExtension(builder.Configuration);
}

builder.Services.AddCustomerInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Startup log with version - helps identify if new code is deployed
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var appVersion = builder.Configuration["CUSTOMER_APP_VERSION"] ?? "0.0.0";
logger.LogWarning("========================================");
logger.LogWarning("CustomerService STARTING - Version: {Version}", appVersion);
logger.LogWarning("CustomerReadAccess policy is ACTIVE (scope token parsing enabled)");
logger.LogWarning("========================================");
app.UseSwaggerExtension(builder.Environment);
app.UseLoggingExtension();
app.UseErrorHandling();

var urls = builder.Configuration["ASPNETCORE_URLS"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var hasHttps = urls?.Contains("https", StringComparison.OrdinalIgnoreCase) == true;
if (hasHttps)
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", (HttpContext context) =>
{
    var config = context.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["CUSTOMER_APP_VERSION"] ?? "0.0.0";
    var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
    var request = context.Request;
    var baseUrl = $"{request.Scheme}://{request.Host}";
    var swaggerUrl = $"{baseUrl}/swagger/index.html";
    var info = new StringBuilder()
        .AppendLine("Customer Service is running")
        .AppendLine($"- Version: {version}")
        .AppendLine($"- Environment: {env.EnvironmentName}")
        .AppendLine($"- Port: {request.Host.Port ?? (request.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ? 443 : 80)}")
        .AppendLine($"- Swagger: {swaggerUrl}")
        .AppendLine("- Base API: /v1/api")
        .AppendLine($"- Time: {DateTimeOffset.UtcNow:u}");

    return Results.Text(info.ToString(), "text/plain");
}).ExcludeFromDescription();

// Health check endpoint for Docker/K8s
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }))
   .ExcludeFromDescription();

app.Run();
