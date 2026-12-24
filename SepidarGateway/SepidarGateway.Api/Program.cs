using System.Text;
using System.Text.Json.Nodes;
using DotNetEnv;
using ConfigCenterExtension;
using ConfigLoaderExtension;
using CacheExtension;
using ErrorHandling;
using HttpClientRestExtension;
using JwtSecurityExtension;
using Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using SepidarExtension;
using SepidarGateway.Api.Endpoints.Device;
using SepidarGateway.Api.Endpoints.Gateway;
using SepidarGateway.Application.Services;
using SepidarGateway.Domain.Interfaces;
using SepidarGateway.Infrastructure.Handlers;
using SepidarGateway.Infrastructure.Http;
using SepidarGateway.Api.Swagger;
using SecretStoreExtension;
using ServiceDiscoveryExtension;
using SwaggerExtension;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

// Ocelot defaults downstream calls to 90 seconds when a route has no QoS
// section. Sepidar catalog reads are full-list calls, so apply the two-minute
// limit consistently to every route that reaches the Sepidar REST server.
var sepidarOcelotWithTimeout = BuildSepidarOcelotWithTimeout(builder.Environment.ContentRootPath);
if (sepidarOcelotWithTimeout is not null)
{
    builder.Configuration.AddJsonStream(sepidarOcelotWithTimeout);
}

builder.AddConfigLoaderExtension();
builder.AddLoggingExtension();

builder.Services.AddErrorHandling();
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);
builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    // SuperAdmin - Full access
    options.AddPolicy("SuperAdminOnly", policy => policy.RequireAssertion(ctx =>
    {
        var roles = ctx.User.FindAll("role").Select(c => c.Value).ToList();
        var allClaims = string.Join(", ", ctx.User.Claims.Select(c => $"{c.Type}={c.Value}"));
        
        var logger = ctx.Resource is HttpContext httpCtx 
            ? httpCtx.RequestServices.GetService<ILogger<Program>>() 
            : null;
        
        logger?.LogInformation("[AUTHZ] SuperAdminOnly check - Roles: {Roles}, AllClaims: {Claims}", 
            roles.Count == 0 ? "(none)" : string.Join(", ", roles), allClaims);
        
        return roles.Any(r => string.Equals(r, "SuperAdmin", StringComparison.Ordinal));
    }));

    // Service-level Authorization Policies
    // Each service can only access its own endpoints
    
    // Identity Service - User authentication management
    options.AddPolicy("IdentityServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or IdentityService scope
            return role == "SuperAdmin" || scope.Contains("identity:write");
        }));

    // OTP Service - OTP generation and verification
    options.AddPolicy("OTPServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or OTPService scope
            return role == "SuperAdmin" || scope.Contains("otp:write");
        }));

    // Customer Service - Customer data management
    options.AddPolicy("CustomerServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or CustomerService scopes (M2M)
            return role == "SuperAdmin" || 
                   scope.Contains("sepidar.customers.read") || 
                   scope.Contains("sepidar.customers.write");
        }));

    // Catalog Service - Product catalog read/write
    options.AddPolicy("CatalogServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or CatalogService scopes (M2M)
            return role == "SuperAdmin" || 
                   scope.Contains("sepidar.catalog.read") || 
                   scope.Contains("sepidar.catalog.write");
        }));

    // Basket Service - Shopping cart management
    options.AddPolicy("BasketServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or BasketService scope
            return role == "SuperAdmin" || scope.Contains("basket:write");
        }));

    // Order Service - Order management
    options.AddPolicy("OrderServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or OrderService scopes (M2M)
            return role == "SuperAdmin" || 
                   scope.Contains("sepidar.orders.read") || 
                   scope.Contains("sepidar.orders.write");
        }));

    // Invoice Service - Invoice generation and management
    options.AddPolicy("InvoiceServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or InvoiceService scopes (M2M)
            return role == "SuperAdmin" || 
                   scope.Contains("sepidar.invoices.read") || 
                   scope.Contains("sepidar.invoices.write");
        }));

    // Payment Service - Payment processing
    options.AddPolicy("PaymentServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or PaymentService scope
            return role == "SuperAdmin" || scope.Contains("payment:write");
        }));

    // Notification Service - Send notifications
    options.AddPolicy("NotificationServiceAccess", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or NotificationService scope
            return role == "SuperAdmin" || scope.Contains("notification:write");
        }));

    // Read-only policies for frontend
    options.AddPolicy("CatalogRead", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            // Anyone can read catalog
            return scope.Contains("catalog:read") || scope.Contains("catalog:write");
        }));

    options.AddPolicy("CustomerRead", policy => 
        policy.RequireAssertion(ctx =>
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            // Own user data or admin or M2M
            return scope.Contains("customer:read") || scope.Contains("customer:write") ||
                   scope.Contains("sepidar.customers.read") || scope.Contains("sepidar.customers.write");
        }));
});
builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);
builder.Services.AddSwaggerGen(options =>
{
    options.DocumentFilter<OcelotProxyDocumentFilter>();
});
builder.Services.AddCacheExtension(builder.Configuration);
builder.Services.AddHttpClientRestExtension(builder.Configuration);
builder.Services.AddSepidarExtension(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddScoped<ISepidarService, SepidarService>();
builder.Services.AddSingleton<ICurlBuilder, CurlBuilder>();
builder.Services.AddTransient<SepidarHeadersHandler>();

builder.Services
    .AddOcelot()
    .AddDelegatingHandler<SepidarHeadersHandler>(true);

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
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Map endpoints - these will be handled by ASP.NET Core routing before Ocelot
app.MapHealthEndpoints();
app.MapRegisterDeviceEndpoints();

// JWT Authorization middleware for /v1 routes (before Ocelot)
app.Use(async (ctx, next) =>
{
    // Only apply to /v1 routes (Ocelot proxy)
    if (!ctx.Request.Path.StartsWithSegments("/v1", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }

    // Check authentication
    if (!ctx.User.Identity?.IsAuthenticated ?? true)
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new { error = "Authentication required" });
        return;
    }

    // Check role claim directly - check both short and long claim type names
    const string RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";
    var roleClaim = ctx.User.FindFirst("role")?.Value ?? ctx.User.FindFirst(RoleClaimType)?.Value;
    var isSuperAdmin = roleClaim == "SuperAdmin" 
        || ctx.User.FindAll("role").Any(c => c.Value == "SuperAdmin")
        || ctx.User.FindAll(RoleClaimType).Any(c => c.Value == "SuperAdmin");
    
    if (isSuperAdmin)
    {
        await next();
        return;
    }

    var scopes = new HashSet<string>(StringComparer.Ordinal);
    foreach (var claim in ctx.User.FindAll("scope"))
    {
        foreach (var scope in claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            scopes.Add(scope);
        }
    }

    bool HasScope(string scope) => scopes.Contains(scope);
    bool IsPath(string prefix) => (ctx.Request.Path.Value ?? string.Empty)
        .StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

    var isWriteOperation = ctx.Request.Method is "POST" or "PUT" or "DELETE";

    // User-facing "Me" routes (not Sepidar).
    if (IsPath("/v1/api/Me/Orders"))
    {
        if (!HasScope("order.self"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { error = "Access denied. Requires order.self scope." });
            return;
        }

        await next();
        return;
    }

    if (IsPath("/v1/api/Me/Invoices"))
    {
        if (!HasScope("invoice.self"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { error = "Access denied. Requires invoice.self scope." });
            return;
        }

        await next();
        return;
    }

    string? readScope = null;
    string? writeScope = null;

    if (IsPath("/v1/api/General/") ||
        IsPath("/v1/api/IsAuthorized") ||
        IsPath("/v1/api/AdministrativeDivisions") ||
        IsPath("/v1/api/Banks") ||
        IsPath("/v1/api/BankAccounts"))
    {
        readScope = "sepidar.common.read";
    }
    else if (IsPath("/v1/api/Currencies") ||
             IsPath("/v1/api/Units") ||
             IsPath("/v1/api/SaleTypes") ||
             IsPath("/v1/api/PriceNoteItems") ||
             IsPath("/v1/api/Properties") ||
             IsPath("/v1/api/Stocks") ||
             IsPath("/v1/api/Items"))
    {
        readScope = "sepidar.catalog.read";
        writeScope = "sepidar.catalog.write";
    }
    else if (IsPath("/v1/api/CustomerGroupings") ||
             IsPath("/v1/api/Customers"))
    {
        readScope = "sepidar.customers.read";
        writeScope = "sepidar.customers.write";
    }
    else if (IsPath("/v1/api/Quotations"))
    {
        readScope = "sepidar.orders.read";
        writeScope = "sepidar.orders.write";
    }
    else if (IsPath("/v1/api/Invoices") ||
             IsPath("/v1/api/Receipts"))
    {
        readScope = "sepidar.invoices.read";
        writeScope = "sepidar.invoices.write";
    }

    if (readScope is null && writeScope is null)
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { error = "Access denied. Route not allowed." });
        return;
    }

    if (isWriteOperation)
    {
        if (writeScope is null || !HasScope(writeScope))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { error = $"Access denied. Requires {writeScope ?? "write scope"}." });
            return;
        }
    }
    else if (!HasScope(readScope) && (writeScope is null || !HasScope(writeScope)))
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { error = $"Access denied. Requires {readScope}." });
        return;
    }

    await next();
});

// Ocelot logging middleware
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/v1", StringComparison.OrdinalIgnoreCase))
    {
        app.Logger.LogInformation("[OCELOT] → {Method} {Path}", ctx.Request.Method, ctx.Request.Path.Value);
        await next();
        app.Logger.LogInformation("[OCELOT] ← {Status} {Path}", ctx.Response.StatusCode, ctx.Request.Path.Value);
    }
    else
    {
        await next();
    }
});

// Ocelot proxy for /v1 routes only
app.MapWhen(
    ctx => ctx.Request.Path.StartsWithSegments("/v1", StringComparison.OrdinalIgnoreCase),
    ocelotApp =>
    {
        ocelotApp.UseOcelot().Wait();
    });

MapRootStatusEndpoint(app);

app.MapFallback("/gateway/{*path}", () => Results.Problem("اندپوینت مورد نظر یافت نشد."));

app.Run();

static void MapRootStatusEndpoint(WebApplication app)
{
    app.MapGet("/", (HttpContext ctx) =>
    {
        var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
        var version = config["SEPIDAR_GATEWAY_APP_VERSION"] ?? "0.0.0";
        var env = ctx.RequestServices.GetRequiredService<IHostEnvironment>();
        var req = ctx.Request;
        var scheme = req.Scheme;
        var host = req.Host.HasValue ? req.Host.Value : "localhost";
        var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
        var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
        var text =
            "Sepidar Gateway is running" + Environment.NewLine +
            $"- Version: {version}" + Environment.NewLine +
            $"- Environment: {env.EnvironmentName}" + Environment.NewLine +
            $"- Port: {port}" + Environment.NewLine +
            $"- Swagger: {swaggerUrl}" + Environment.NewLine +
            "- Base API: /v1/api" + Environment.NewLine +
            $"- Time: {DateTimeOffset.UtcNow:u}";
        return Results.Text(text, "text/plain");
    }).ExcludeFromDescription();
}

static Stream? BuildSepidarOcelotWithTimeout(string contentRootPath)
{
    const int sepidarTimeoutMilliseconds = 120_000;
    var ocelotPath = Path.Combine(contentRootPath, "ocelot.json");

    if (!File.Exists(ocelotPath))
    {
        return null;
    }

    try
    {
        var root = JsonNode.Parse(File.ReadAllText(ocelotPath))?.AsObject();
        var routes = root?["Routes"]?.AsArray();
        if (root is null || routes is null)
        {
            return null;
        }

        foreach (var route in routes)
        {
            if (route is not JsonObject routeObject || routeObject["DownstreamHostAndPorts"] is not JsonArray downstreams)
            {
                continue;
            }

            var reachesSepidar = false;
            foreach (var downstream in downstreams)
            {
                if (downstream is JsonObject downstreamObject &&
                    downstreamObject["Port"]?.GetValue<int>() == 7373)
                {
                    reachesSepidar = true;
                    break;
                }
            }

            if (reachesSepidar)
            {
                routeObject["QoSOptions"] = new JsonObject
                {
                    ["TimeoutValue"] = sepidarTimeoutMilliseconds
                };
            }
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[SepidarGateway] Could not apply downstream timeout policy: {ex.Message}");
        return null;
    }
}
