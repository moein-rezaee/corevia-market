using System;
using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using ConfigLoaderExtension;
using OTPService.Application;
using ErrorHandling;
using Logging;
using SwaggerExtension;
using CacheExtension;
using JwtSecurityExtension;
using SecretStoreExtension;
using ConfigCenterExtension;
using ServiceDiscoveryExtension;
using OTPService.Domain.Interfaces;
using OTPService.Application.Features.OTP.Services;
using OTPService.Application.Features.OTP.Options;
using OTPService.Infrastructure.Notification;
using Microsoft.Extensions.Hosting;

RuntimeEnvironmentFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();

builder.AddLoggingExtension();

builder.Services.AddControllers();
builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);

builder.Services.AddMediatR(cfg => {
    cfg.RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly);
});

builder.Services.AddValidatorsFromAssemblyContaining<AssemblyMarker>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddErrorHandling();

// Centralized runtime configuration and secrets abstractions
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireClaim("role", "SuperAdmin"));
    
    // Service-level access: OTPService
    options.AddPolicy("OTPServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            // SuperAdmin or OTPService scope
            return role == "SuperAdmin" || scope.Contains("otp.write");
        }));
});

builder.Services.AddCacheExtension(builder.Configuration);
builder.Services.AddSingleton<IOtpNotificationQueue, OtpNotificationQueue>();
builder.Services.AddHostedService<OtpNotificationWorker>();
// Use Notification service via HTTP, not direct SMS providers
builder.Services.AddHttpClient<INotificationClient, NotificationHttpClient>();

builder.Services.Configure<OtpOptions>(builder.Configuration.GetSection("Otp"));
builder.Services.AddScoped<IOtpService, OtpService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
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

// Root info endpoint (plain text)
app.MapGet("/", (HttpContext ctx) =>
{
    var config = ctx.RequestServices.GetRequiredService<IConfiguration>();
    var version = config["OTP_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("OTP Service is running")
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
