using System;
using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using ConfigLoaderExtension;
using NotificationService.Application;
using NotificationService.Application.Features.Notifications.Options;
using NotificationService.Domain.Ports;
using NotificationService.Infrastructure.Push;
using NotificationService.Infrastructure.Repositories;
using ErrorHandling;
using Logging;
using SwaggerExtension;
using SmsExtension;
using JwtSecurityExtension;
using PushNotificationExtension;
using SecretStoreExtension;
using ConfigCenterExtension;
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
builder.Services.Configure<NotificationSmsOptions>(builder.Configuration.GetSection(NotificationSmsOptions.SectionName));
builder.Services.Configure<NotificationPushOptions>(builder.Configuration.GetSection(NotificationPushOptions.SectionName));

// Centralized runtime configuration and secrets abstractions
builder.Services.AddConfigCenterExtension(builder.Configuration);
builder.Services.AddSecretStoreExtension(builder.Configuration);

builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireClaim("role", "SuperAdmin"));
    
    // Service-level access: NotificationService
    options.AddPolicy("NotificationServiceAccess", policy =>
        policy.RequireAssertion(ctx =>
        {
            var role = ctx.User.FindFirst("role")?.Value ?? "";
            var scope = ctx.User.FindFirst("scope")?.Value ?? "";
            // SuperAdmin or NotificationService scope
            return role == "SuperAdmin" || scope.Contains("notification.write");
        }));
});

builder.Services.AddSmsExtension(builder.Configuration);

// Web Push services - using shared extension
builder.Services.AddPushNotificationExtensionWithValidation(builder.Configuration);
var pushSubscriptionsDbPath = builder.Configuration["PUSH_SUBSCRIPTIONS_DB_PATH"]
    ?? builder.Configuration["PushSubscriptionsDbPath"]
    ?? Path.Combine(AppContext.BaseDirectory, "data", "push-subscriptions.json");
builder.Services.AddSingleton<IPushSubscriptionRepository>(_ =>
    new PersistentPushSubscriptionRepository(pushSubscriptionsDbPath));
builder.Services.AddSingleton<IPushPreferencesRepository, InMemoryPushPreferencesRepository>();
builder.Services.AddSingleton<IPushNotificationProvider, WebPushProvider>();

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
    var version = config["NOTIFICATION_APP_VERSION"] ?? "0.0.0";
    var req = ctx.Request;
    var scheme = req.Scheme;
    var host = req.Host.HasValue ? req.Host.Value : "localhost";
    var port = req.Host.Port?.ToString() ?? (scheme == "https" ? "443" : "80");
    var swaggerUrl = $"{scheme}://{host}/swagger/index.html";
    var sb = new StringBuilder()
        .AppendLine("Notification Service is running")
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
