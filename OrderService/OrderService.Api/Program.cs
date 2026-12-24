using ServiceAuthExtension;
using System.Security.Claims;
using System.Text;
using CacheExtension;
using ConfigLoaderExtension;
using DataSyncExtension;
using ErrorHandling;
using EventBus;
using FluentValidation;
using FluentValidation.AspNetCore;
using HttpClientRestExtension;
using BusinessIdExtension;
using Logging;
using MessagingExtension;
using OrderService.Infrastructure;
using OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;
using ServiceDiscoveryExtension;
using SwaggerExtension;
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

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(OrderService.Application.AssemblyMarker).Assembly));
builder.Services.Configure<WalletTopUpIdempotencyOptions>(
    builder.Configuration.GetSection("Order:WalletTopUp"));
builder.Services.AddValidatorsFromAssemblyContaining<OrderService.Application.AssemblyMarker>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddErrorHandling();

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SuperAdmin", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(ctx =>
            ctx.User.Claims.Any(c =>
                (c.Type == "role" || c.Type == ClaimTypes.Role) &&
                string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal)));
    })
    .AddPolicy("OrderServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "order.write", StringComparison.Ordinal));
        }))
    .AddPolicy("OrderSelf", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "order.self", StringComparison.Ordinal));
        }))
    .AddPolicy("OrdersReadAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "orders.read", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "order.write", StringComparison.Ordinal));
        }))
    .AddPolicy("OrdersStatusAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "orders.status", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "order.write", StringComparison.Ordinal));
        }));

static bool IsSuperAdmin(ClaimsPrincipal user)
{
    return user.Claims.Any(c =>
        (c.Type == "role" || c.Type == ClaimTypes.Role) &&
        string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal));
}
builder.Services.AddBusinessIdExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
builder.Services.AddHttpClientRestExtension(builder.Configuration);
builder.Services.AddCacheExtension(builder.Configuration);
builder.Services.AddDataSyncExtension(builder.Configuration);
// Event publishing authentication: without these providers an enabled EventBus:AuthEnabled
// fails every publish with "EventBus authentication token was empty". Same registration as
// InvoiceService and CatalogService.
builder.Services.AddServiceEventAuth();
builder.Services.AddEventBusExtension(builder.Configuration);

builder.Services.AddMessagingExtension(builder.Configuration);

builder.Services.AddOrderInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();


var provider = app.Configuration["ServiceProvider:DefaultProvider"]
               ?? Environment.GetEnvironmentVariable("SERVICE_PROVIDER")
               ?? "SepidarRest";
var useSepidarDb = provider.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase)
                   || provider.Equals("DB", StringComparison.OrdinalIgnoreCase);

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

app.MapGet("/", (HttpContext ctx) =>
{
    var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["ORDER_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("Order Service is running")
        .AppendLine($"- Version: {version}")
        .AppendLine($"- Environment: {ctx.RequestServices.GetRequiredService<IHostEnvironment>().EnvironmentName}")
        .AppendLine($"- Port: {port}")
        .AppendLine($"- Swagger: {swaggerUrl}")
        .AppendLine("- Base API: /v1/api")
        .AppendLine($"- Time: {DateTimeOffset.UtcNow:u}");
    return Results.Text(sb.ToString(), "text/plain");
}).ExcludeFromDescription();

// Health check endpoint for Docker/K8s
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }))
   .ExcludeFromDescription();

app.Run();
