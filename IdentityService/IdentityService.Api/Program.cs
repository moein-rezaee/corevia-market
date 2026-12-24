using System.Security.Claims;
using System.Text;
using ConfigCenterExtension;
using ConfigLoaderExtension;
using ErrorHandling;
using FluentValidation;
using FluentValidation.AspNetCore;
using IdentityService.Application;
using IdentityService.Application.Features.Identity.Options;
using IdentityService.Application.Features.Identity.Services;
using IdentityService.Domain.Interfaces;
using IdentityService.Infrastructure;
using Logging;
using MediatR;
using Microsoft.Extensions.Hosting;
using SecretStoreExtension;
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

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly));
builder.Services.AddValidatorsFromAssemblyContaining<AssemblyMarker>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddErrorHandling();

// Centralized runtime configuration and secrets abstractions
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);

// Options (bind non-sensitive from appsettings; secrets from env via Configuration)
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .PostConfigure(options =>
    {
        var secret = builder.Configuration["JWT_SECRET"];
        if (!string.IsNullOrWhiteSpace(secret)) options.Secret = secret!;
    })
    .Validate(options =>
    {
        var len = Encoding.UTF8.GetByteCount(options.Secret ?? string.Empty);
        return len >= 16; // 128-bit minimum for HS256
    }, "JWT secret must be at least 16 bytes (set JWT_SECRET env).")
    .ValidateOnStart();

builder.Services
    .AddOptions<RootAdminOptions>()
    .Configure(options =>
    {
        options.PhoneNumber = builder.Configuration["IDENTITY_ROOT_PHONE"];
    });

builder.Services
    .AddOptions<IdentityClientOptions>()
    .Bind(builder.Configuration.GetSection("IdentityClient"))
    .PostConfigure(options =>
    {
        // Override DefaultPublicClientId from env if provided
        var envClientId = builder.Configuration["IDENTITY_DEFAULT_PUBLIC_CLIENT_ID"];
        if (!string.IsNullOrWhiteSpace(envClientId))
        {
            options.DefaultPublicClientId = envClientId;
        }

        // Override M2M client secrets from env (format: M2M_<CLIENT_ID_UPPER>_SECRET)
        if (options.M2MClients is not null)
        {
            foreach (var (clientId, config) in options.M2MClients)
            {
                var envKey = string.IsNullOrWhiteSpace(config.RequiredSecretKey)
                    ? $"M2M_{clientId.ToUpperInvariant().Replace("-", "_")}_SECRET"
                    : config.RequiredSecretKey;
                var secret = builder.Configuration[envKey];
                if (!string.IsNullOrWhiteSpace(secret))
                {
                    config.Secret = secret;
                }
            }
        }
    });

builder.Services.AddJwtSecurityExtension(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(ctx =>
            ctx.User.Claims.Any(c =>
                (c.Type == "role" || c.Type == ClaimTypes.Role) &&
                string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal)));
    });

    // Service-level access: IdentityService
    options.AddPolicy("IdentityServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "identity.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("IdentitySelf", policy =>
        policy.RequireAssertion(ctx =>
        {
            if (IsSuperAdmin(ctx.User))
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "identity.self", StringComparison.Ordinal));
        }));
});

static bool IsSuperAdmin(ClaimsPrincipal user)
{
    return user.Claims.Any(c =>
        (c.Type == "role" || c.Type == ClaimTypes.Role) &&
        string.Equals(c.Value, "SuperAdmin", StringComparison.Ordinal));
}

builder.Services.AddIdentityInfrastructure(builder.Configuration);

// JWT service
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IIdentitySeedService, IdentitySeedService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var dbInitializer = scope.ServiceProvider.GetRequiredService<IDbInitializer>();
        await dbInitializer.InitializeAsync();
        Console.WriteLine("✅ Database initialization completed successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Database initialization failed: {ex.Message}");
        Console.WriteLine($"Exception Type: {ex.GetType().Name}");
        Console.WriteLine($"Stack Trace: {ex.StackTrace}");
        throw;
    }
}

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

// Root info endpoint (plain text)
app.MapGet("/", (HttpContext ctx) =>
{
    var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["IDENTITY_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("Identity Service is running")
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
