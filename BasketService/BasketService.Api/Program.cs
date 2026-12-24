using System.Security.Claims;
using System.Text;
using BasketService.Application;
using BasketService.Infrastructure;
using ConfigLoaderExtension;
using ErrorHandling;
using FluentValidation;
using FluentValidation.AspNetCore;
using Logging;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceDiscoveryExtension;
using SwaggerExtension;
using JwtSecurityExtension;

RuntimeEnvironmentFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireClaim("role", "SuperAdmin"));
    
    // Service-level access: BasketService
    options.AddPolicy("BasketServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            // SuperAdmin or BasketService scope
            if (role == "SuperAdmin")
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "basket.write", StringComparison.Ordinal));
        }));

    options.AddPolicy("BasketSelf", policy =>
        policy.RequireAssertion(ctx =>
        {
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            if (role == "SuperAdmin")
            {
                return true;
            }

            return ctx.User.FindAll("scope")
                .Any(c => string.Equals(c.Value, "basket.self", StringComparison.Ordinal));
        }));
});

builder.Services.AddBasketInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Initialize database via Infrastructure layer (Ports & Adapters pattern)
using (var scope = app.Services.CreateScope())
{
    var dbInitializer = scope.ServiceProvider.GetRequiredService<BasketService.Domain.Ports.IDbInitializer>();
    await dbInitializer.InitializeAsync();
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

app.MapGet("/", (HttpContext ctx) =>
{
    var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["BASKET_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("Basket Service is running")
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
