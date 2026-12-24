using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;

namespace SepidarGateway.Api.Endpoints.Gateway;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var configuration = endpoints.ServiceProvider.GetRequiredService<IConfiguration>();
        var healthPath = configuration.GetValue<string>("Gateway:Health:Path") ?? "/gateway/v1/api/Health";

        endpoints.MapGet(healthPath, GetHealth)
            .WithTags("Gateway");
    }

    private static IResult GetHealth()
        => Results.Ok(new
        {
            status = "Healthy",
            timestamp = DateTimeOffset.UtcNow
        });
}

