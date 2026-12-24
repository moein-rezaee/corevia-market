using System.Security.Claims;
using System.Text;
using CacheExtension;
using ConfigCenterExtension;
using ConfigLoaderExtension;
using DataSyncExtension;
using ErrorHandling;
using EventBus;
using FluentValidation;
using FluentValidation.AspNetCore;
using HttpClientRestExtension;
using BusinessIdExtension;
using Logging;
using MediatR;
using InvoiceService.Application;
using InvoiceService.Infrastructure;
using MessagingExtension;
using ServiceAuthExtension;
using ServiceDiscoveryExtension;
using SecretStoreExtension;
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
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);

builder.AddLoggingExtension();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly));
builder.Services.AddValidatorsFromAssemblyContaining<AssemblyMarker>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddErrorHandling();

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(ctx =>
            ctx.User.Claims.Any(c =>
                (c.Type == "role" || c.Type == System.Security.Claims.ClaimTypes.Role) &&
                string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal)));
    });
    
    // Service-level access: InvoiceService
    options.AddPolicy("InvoiceServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "invoice.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("PosPaymentConfirmation", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(ctx =>
            string.Equals(
                ctx.User.FindFirst("token_type")?.Value,
                "service",
                StringComparison.Ordinal) &&
            string.Equals(
                ctx.User.FindFirst("client_id")?.Value,
                "pos-service",
                StringComparison.Ordinal) &&
            HasScope(ctx.User, "invoice.payment.confirm"));
    });

    options.AddPolicy("InvoiceSelf", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "invoice.self", StringComparison.Ordinal));
        }));

    options.AddPolicy("InvoiceReadAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "invoices.read", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "invoice.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("InvoiceWriteAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c =>
                    string.Equals(c.Value, "invoices.create", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "sepidar.invoices.write", StringComparison.Ordinal) ||
                    string.Equals(c.Value, "invoice.write", StringComparison.Ordinal));
        }));
});

static bool IsSuperAdmin(ClaimsPrincipal user)
{
    return user.Claims.Any(c =>
        (c.Type == "role" || c.Type == ClaimTypes.Role) &&
        string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal));
}

static bool HasScope(ClaimsPrincipal user, string scope)
{
    return user.Claims
        .Where(c => c.Type is "scope" or "scp")
        .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Any(value => string.Equals(value, scope, StringComparison.Ordinal));
}
builder.Services.AddBusinessIdExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
builder.Services.AddHttpClientRestExtension(builder.Configuration);
builder.Services.AddCacheExtension(builder.Configuration);
builder.Services.AddDataSyncExtension(builder.Configuration);
builder.Services.AddMessagingExtension(builder.Configuration);
builder.Services.AddServiceEventAuth();
builder.Services.AddEventBusExtension(builder.Configuration);

builder.Services.AddInvoiceInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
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

app.MapGet("/", (HttpContext ctx) =>
{
    var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["INVOICE_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("Invoice Service is running")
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
