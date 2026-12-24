using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using ConfigCenterExtension;
using ConfigLoaderExtension;
using ErrorHandling;
using Logging;
using Microsoft.Extensions.Hosting;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using SwaggerExtension;
using JwtSecurityExtension;
using SecretStoreExtension;
using ServiceDiscoveryExtension;
using MMLib.SwaggerForOcelot;

RuntimeEnvironmentFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();

// Merge Ocelot route files BEFORE registering services (SwaggerForOcelot needs Routes in config)
var ocelotPaths = builder.Configuration.GetSection("Ocelot:ConfigPaths").Get<string[]>() ?? Array.Empty<string>();
if (ocelotPaths.Length == 0)
{
    Console.WriteLine("[Gateway] Warning: no Ocelot ConfigPaths were found in configuration.");
}
else
{
    Console.WriteLine($"[Gateway] Loading {ocelotPaths.Length} Ocelot fragments from: {string.Join(", ", ocelotPaths)}");
}
// Also auto-discover any mounted fragments under /app/ocelot
try
{
    var mountedDir = "/app/ocelot";
    if (Directory.Exists(mountedDir))
    {
        var discovered = Directory.GetFiles(mountedDir, "*.json", SearchOption.TopDirectoryOnly);
        ocelotPaths = ocelotPaths.Concat(discovered).Distinct().ToArray();
        Console.WriteLine($"[Gateway] Discovered {discovered.Length} Ocelot fragments in {mountedDir}");
    }
}
catch { /* ignore fs errors */ }

var mergedJson = BuildMergedOcelotJson(ocelotPaths);
if (!string.IsNullOrWhiteSpace(mergedJson))
{
    var stream = new MemoryStream(Encoding.UTF8.GetBytes(mergedJson));
    builder.Configuration.AddJsonStream(stream);
    Console.WriteLine("[Gateway] Merged Ocelot routes into configuration");
}

builder.AddLoggingExtension();

builder.Services.AddControllers();
builder.Services.AddErrorHandling();
builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);

// Centralized runtime configuration and secrets abstractions
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);

// Authorization policies for service access control
builder.Services.AddAuthorization(options =>
{
    // SuperAdmin - Full access
    options.AddPolicy("SuperAdminOnly", policy => 
        policy.RequireAssertion(ctx => ctx.User.FindFirst("role")?.Value == "SuperAdmin"));

    // Service-level read/write access
    options.AddPolicy("CatalogRead", policy => 
        policy.RequireAssertion(ctx => 
        {
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            return scope.Contains("catalog:read") || scope.Contains("catalog:write");
        }));

    options.AddPolicy("CatalogWrite", policy => 
        policy.RequireAssertion(ctx => 
            ctx.User.FindFirst("scope")?.Value?.Contains("catalog:write") == true));

    options.AddPolicy("BasketWrite", policy => 
        policy.RequireAssertion(ctx => 
            ctx.User.FindFirst("scope")?.Value?.Contains("basket:write") == true));

    options.AddPolicy("OrderWrite", policy => 
        policy.RequireAssertion(ctx => 
            ctx.User.FindFirst("scope")?.Value?.Contains("order:write") == true));

    options.AddPolicy("PaymentWrite", policy => 
        policy.RequireAssertion(ctx => 
            ctx.User.FindFirst("scope")?.Value?.Contains("payment:write") == true));

    options.AddPolicy("CustomerWrite", policy => 
        policy.RequireAssertion(ctx => 
            ctx.User.FindFirst("scope")?.Value?.Contains("customer:write") == true));
});

// SwaggerForOcelot must be registered AFTER Routes are in configuration
builder.Services.AddSwaggerForOcelot(builder.Configuration);
builder.Services.AddOcelot(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseSwaggerExtension(builder.Environment);
app.UseLoggingExtension();
app.UseErrorHandling();
try
{
    app.UseSwaggerForOcelotUI(opt =>
    {
        opt.PathToSwaggerGenerator = "/swagger/docs";
    });
}
catch (Exception ex)
{
    // Keep gateway runtime available even if centralized SwaggerEndPoints shape is invalid.
    app.Logger.LogError(ex, "[Gateway] SwaggerForOcelot UI initialization failed. Continuing without aggregated Swagger UI.");
}

var urls = builder.Configuration["ASPNETCORE_URLS"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var hasHttps = urls?.Contains("https", StringComparison.OrdinalIgnoreCase) == true;
if (hasHttps)
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Root status endpoint (plain text)
MapRootStatusEndpoint(app);

// Ocelot reverse proxy
app.MapControllers();
await app.UseOcelot();

app.Run();

static string BuildMergedOcelotJson(IEnumerable<string> paths)
{
    var routeFragments = new List<string>();
    var processedFiles = 0;
    var skippedFiles = 0;
    
    foreach (var rawPath in paths)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            Console.WriteLine($"[Gateway] ⚠️  Skipping empty path");
            continue;
        }
        
        var path = Path.GetFullPath(rawPath);
        
        if (!File.Exists(path))
        {
            Console.WriteLine($"[Gateway] ❌ File NOT found: {path}");
            skippedFiles++;
            continue;
        }

        try
        {
            Console.WriteLine($"[Gateway] 📄 Processing: {path}");
            var content = File.ReadAllText(path);
            using var doc = JsonDocument.Parse(content);
            
            if (doc.RootElement.TryGetProperty("Routes", out var routes) && routes.ValueKind == JsonValueKind.Array)
            {
                var routeCount = 0;
                foreach (var route in routes.EnumerateArray())
                {
                    routeFragments.Add(AddProductTimeout(route));
                    routeCount++;
                }
                Console.WriteLine($"[Gateway] ✅ Loaded {routeCount} route(s) from {Path.GetFileName(path)}");
                processedFiles++;
            }
            else
            {
                Console.WriteLine($"[Gateway] ⚠️  No Routes array found in {Path.GetFileName(path)}");
                skippedFiles++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Gateway] ❌ Error parsing {Path.GetFileName(path)}: {ex.Message}");
            skippedFiles++;
        }
    }

    Console.WriteLine($"[Gateway] 📊 Summary: {processedFiles} file(s) processed, {skippedFiles} skipped, {routeFragments.Count} total route(s)");
    
    var routesJoined = string.Join(",", routeFragments);
    var merged = $"{{\n  \"Routes\": [ {routesJoined} ],\n  \"GlobalConfiguration\": {{ \"RequestIdKey\": \"X-Correlation-Id\" }}\n}}";
    return merged;
}

static string AddProductTimeout(JsonElement route)
{
    const int productTimeoutMilliseconds = 120_000;

    if (!route.TryGetProperty("UpstreamPathTemplate", out var upstreamPath) ||
        upstreamPath.ValueKind != JsonValueKind.String ||
        !(upstreamPath.GetString()?.StartsWith("/v1/api/Product", StringComparison.OrdinalIgnoreCase) ?? false))
    {
        return route.GetRawText();
    }

    var routeObject = JsonNode.Parse(route.GetRawText())?.AsObject();
    if (routeObject is null)
    {
        return route.GetRawText();
    }

    // Ocelot's implicit downstream timeout is 90 seconds. Product reads can
    // legitimately take longer while Sepidar rebuilds its full catalog cache.
    routeObject["QoSOptions"] = new JsonObject
    {
        ["TimeoutValue"] = productTimeoutMilliseconds
    };

    return routeObject.ToJsonString();
}

static void MapRootStatusEndpoint(WebApplication app)
{
    // Health check endpoint for Docker/K8s
    app.MapWhen(ctx => ctx.Request.Path == "/health", branch =>
    {
        branch.Run(async context =>
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { status = "healthy", timestamp = DateTimeOffset.UtcNow });
        });
    });

    app.MapWhen(ctx => ctx.Request.Path == "/", branch =>
        {
            branch.Run(context =>
        {
            var config = context.RequestServices.GetRequiredService<IConfiguration>();
            var version = config["GATEWAY_APP_VERSION"] ?? "0.0.0";
            var req = context.Request;
            var scheme = req.Scheme;
            var host = req.Host.HasValue ? req.Host.Value : "localhost";
            var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
            var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
            var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
            var sb = new StringBuilder()
                .AppendLine("Gateway is running")
                .AppendLine($"- Version: {version}")
                .AppendLine($"- Environment: {env.EnvironmentName}")
                .AppendLine($"- Port: {port}")
                .AppendLine($"- Swagger: {swaggerUrl}")
                .AppendLine("- Base API: /v1/api")
                .AppendLine($"- Time: {DateTimeOffset.UtcNow:u}");
            context.Response.ContentType = "text/plain";
            return context.Response.WriteAsync(sb.ToString(), context.RequestAborted);
        });
    });
}
