using System.Security.Claims;
using System.Text;
using CatalogService.Infrastructure;
using CatalogService.Api.Services.Products;
using CatalogService.Application.Common.Behaviors;
using CatalogService.Application.Common.Configuration;
using ApplicationAssemblyMarker = CatalogService.Application.AssemblyMarker;
using CacheExtension;
using ConfigLoaderExtension;
using DataSyncExtension;
using ErrorHandling;
using EventBus;
using FluentValidation;
using FluentValidation.AspNetCore;
using HttpClientRestExtension;
using Logging;
using MediatR;
using MessagingExtension;
using ServiceAuthExtension;
using ServiceDiscoveryExtension;
using SwaggerExtension;
using JwtSecurityExtension;
using CatalogService.Infrastructure.SepidarDB.Resilience;

RuntimeEnvironmentFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();

builder.Services.Configure<ProductVisibilityOptions>(
    builder.Configuration.GetSection(ProductVisibilityOptions.SectionName));
builder.Services.Configure<CheckoutValidationOptions>(
    builder.Configuration.GetSection(CheckoutValidationOptions.SectionName));

builder.AddLoggingExtension();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Accept both camelCase and PascalCase for incoming requests
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        // Use camelCase for outgoing responses (Web standard)
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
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

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireClaim("role", "SuperAdmin"));

    // Service-level access: CatalogService
    options.AddPolicy("CatalogServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "catalog.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("CatalogReadAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "catalog.read", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "catalog.validate", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "catalog.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("CatalogValidateAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "catalog.read", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "catalog.validate", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "catalog.write", StringComparison.Ordinal));
        }));
});

static bool IsSuperAdmin(ClaimsPrincipal user)
{
    return user.Claims.Any(c =>
        (c.Type == "role" || c.Type == ClaimTypes.Role) &&
        string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal));
}

builder.Services.AddHttpClientRestExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
builder.Services.AddServiceAuthExtension(builder.Configuration);
builder.Services.AddServiceEventAuth();
builder.Services.AddCacheExtension(builder.Configuration);
builder.Services.AddDataSyncExtension(builder.Configuration);
builder.Services.AddMessagingExtension(builder.Configuration);
builder.Services.AddEventBusExtension(builder.Configuration);
builder.Services.AddCatalogInfrastructure(builder.Configuration);
builder.Services.AddSingleton<IWithoutImageExcelReportJobService, WithoutImageExcelReportJobService>();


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
    var version = config["CATALOG_APP_VERSION"] ?? "0.0.0";
    var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
    var request = context.Request;
    var baseUrl = $"{request.Scheme}://{request.Host}";
    var swaggerUrl = $"{baseUrl}/swagger/index.html";
    var port = request.Host.Port ?? (request.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ? 443 : 80);
    var info = new StringBuilder()
        .AppendLine("Catalog Service is running")
        .AppendLine($"- Version: {version}")
        .AppendLine($"- Environment: {env.EnvironmentName}")
        .AppendLine($"- Port: {port}")
        .AppendLine($"- Swagger: {swaggerUrl}")
        .AppendLine("- Base API: /v1/api")
        .AppendLine($"- Time: {DateTimeOffset.UtcNow:u}");

    return Results.Text(info.ToString(), "text/plain");
}).ExcludeFromDescription();

// Health check endpoint for Docker/K8s
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }))
   .ExcludeFromDescription();

app.Run();
