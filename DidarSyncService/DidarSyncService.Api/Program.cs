using System.Security.Claims;
using System.Text;
using ConfigLoaderExtension;
using DataSyncExtension;
using DidarSyncService.Application;
using DidarSyncService.Infrastructure;
using DidarSyncService.Infrastructure.Startup;
using EventBus;
using JwtSecurityExtension;
using Logging;
using MessagingExtension;
using ServiceAuthExtension;
using ServiceDiscoveryExtension;
using SwaggerExtension;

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
builder.Services.AddDidarSyncApplication(builder.Configuration);
builder.Services.AddJwtSecurityExtension(builder.Configuration);
builder.Services.AddDataSyncExtension(builder.Configuration);
builder.Services.AddMessagingExtension(builder.Configuration);
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
builder.Services.AddServiceAuthExtension(builder.Configuration);
builder.Services.AddServiceEventAuth();
builder.Services.AddEventBusExtension(builder.Configuration);
builder.Services.AddDidarSyncInfrastructure(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("DidarSyncRead", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context =>
            IsSuperAdmin(context.User) ||
            context.User.FindAll("scope").Any(scope =>
                string.Equals(scope.Value, "didarsync.read", StringComparison.Ordinal) ||
                string.Equals(scope.Value, "didarsync.write", StringComparison.Ordinal)));
    });

    options.AddPolicy("DidarSyncWrite", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context =>
            IsSuperAdmin(context.User) ||
            context.User.FindAll("scope").Any(scope =>
                string.Equals(scope.Value, "didarsync.write", StringComparison.Ordinal)));
    });

    options.AddPolicy("DidarSync", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context =>
            IsSuperAdmin(context.User) ||
            context.User.FindAll("scope").Any(scope =>
                string.Equals(scope.Value, "didarsync.write", StringComparison.Ordinal) ||
                string.Equals(scope.Value, "didarsync.read", StringComparison.Ordinal)));
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var startupInitializer = scope.ServiceProvider.GetRequiredService<DidarSyncStartupDependencyInitializer>();
    await startupInitializer.WaitUntilReadyAsync();
}

app.UseSwaggerExtension(builder.Environment);
app.UseLoggingExtension();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", (HttpContext context) =>
{
    var version = context.RequestServices
        .GetRequiredService<IConfiguration>()["DIDARSYNC_APP_VERSION"] ?? "0.0.0";
    var request = context.Request;
    var swaggerUrl = $"{request.Scheme}://{request.Host}/swagger/index.html";

    var response = new StringBuilder()
        .AppendLine("DidarSync Service is running")
        .AppendLine($"- Version: {version}")
        .AppendLine($"- Environment: {context.RequestServices.GetRequiredService<IHostEnvironment>().EnvironmentName}")
        .AppendLine($"- Swagger: {swaggerUrl}")
        .AppendLine("- Base API: /v1/api");

    return Results.Text(response.ToString(), "text/plain");
}).ExcludeFromDescription();

app.MapGet("/v1/api/health", () => Results.Ok(new
{
    status = "healthy",
    service = "DidarSyncService",
    timestamp = DateTimeOffset.UtcNow
}))
.WithName("Health")
.WithTags("Health");

app.MapGet("/health", () => Results.Redirect("/v1/api/health"))
    .ExcludeFromDescription();

app.Run();

static bool IsSuperAdmin(ClaimsPrincipal user)
{
    return user.Claims.Any(claim =>
        (claim.Type == "role" || claim.Type == ClaimTypes.Role) &&
        string.Equals(claim.Value, "SuperAdmin", StringComparison.Ordinal));
}
