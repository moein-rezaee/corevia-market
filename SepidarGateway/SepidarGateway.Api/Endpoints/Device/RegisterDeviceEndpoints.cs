using System.Net.Http;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using SepidarGateway.Api.Contracts.Device;
using SepidarGateway.Domain.Interfaces;

namespace SepidarGateway.Api.Endpoints.Device;

public static class RegisterDeviceEndpoints
{
    public static void MapRegisterDeviceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var configuration = endpoints.ServiceProvider.GetRequiredService<IConfiguration>();
        var sepidarRegisterPath = configuration.GetValue<string>("Sepidar:RegisterDevice:Endpoint") ?? "/api/Devices/Register";
        var deviceRegisterRouteV1 = CombineRoute("/gateway/v1", sepidarRegisterPath);

        endpoints.MapPost(deviceRegisterRouteV1, RegisterDeviceAsync)
            .WithName("SepidarRegisterDevice")
            .WithTags("Device")
            .RequireAuthorization()
            .WithOpenApi(operation =>
            {
                operation.Summary = "ثبت دستگاه و ورود کاربر در سپیدار";
                operation.Description = "سریال دستگاه را دریافت می‌کند، رجیستر دستگاه را انجام می‌دهد و در ادامه فرآیند لاگین کاربر را نیز تکمیل می‌کند. نیازمند نقش SuperAdmin است.";
                return operation;
            });

        endpoints.MapGet(deviceRegisterRouteV1, RequirePostForRegister)
            .ExcludeFromDescription();
    }

    private static string CombineRoute(string versionPrefix, string endpoint)
    {
        versionPrefix ??= string.Empty;
        endpoint ??= string.Empty;

        static string Normalize(string s, bool leading)
            => string.IsNullOrWhiteSpace(s)
                ? string.Empty
                : leading
                    ? "/" + s.Trim().Trim('/')
                    : s.Trim().Trim('/');

        var v = Normalize(versionPrefix, leading: true);
        var ep = Normalize(endpoint, leading: false);
        return string.IsNullOrEmpty(ep) ? v : $"{v}/{ep}";
    }

    private static async Task<IResult> RegisterDeviceAsync(
        RegisterDeviceGatewayRequest request,
        ISepidarService sepidarService,
        HttpContext httpContext,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Log all claims for debugging
        var claims = httpContext.User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
        logger.LogInformation("[REGISTER_DEVICE] User claims: {Claims}", string.Join(", ", claims));
        
        // Check SuperAdmin role manually
        var roleClaim = httpContext.User.FindFirst("role")?.Value 
            ?? httpContext.User.FindFirst(ClaimTypes.Role)?.Value;
        var phoneClaim = httpContext.User.FindFirst("phone")?.Value;
        var configuredRootPhone = httpContext.RequestServices
            .GetRequiredService<IConfiguration>()["IDENTITY_ROOT_PHONE"] ?? "09150501658";
        var isSuperAdmin = roleClaim == "SuperAdmin" 
            || httpContext.User.HasClaim("role", "SuperAdmin")
            || httpContext.User.HasClaim(ClaimTypes.Role, "SuperAdmin")
            || (!string.IsNullOrWhiteSpace(phoneClaim) &&
                string.Equals(phoneClaim, configuredRootPhone, StringComparison.Ordinal));
        
        logger.LogInformation(
            "[REGISTER_DEVICE] RoleClaim: {Role}, Phone: {Phone}, RootPhoneMatch: {RootPhoneMatch}, IsSuperAdmin: {IsSuperAdmin}",
            roleClaim,
            phoneClaim,
            string.Equals(phoneClaim, configuredRootPhone, StringComparison.Ordinal),
            isSuperAdmin);
        
        if (!isSuperAdmin)
        {
            logger.LogWarning("[REGISTER_DEVICE] Access denied - SuperAdmin role required");
            return Results.Json(new { error = "Access denied. SuperAdmin role required." }, statusCode: StatusCodes.Status403Forbidden);
        }
        
        logger.LogInformation("[REGISTER_DEVICE] Request received for serial: {Serial}", request.Serial);

        if (string.IsNullOrWhiteSpace(request.Serial))
        {
            return Results.BadRequest(new { message = "ارسال سریال دستگاه الزامی است." });
        }

        try
        {
            var response = await sepidarService.RegisterDeviceAndLoginAsync(request.Serial, cancellationToken).ConfigureAwait(false);
            return Results.Json(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Problem(ex.Message);
        }
        catch (HttpRequestException ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status502BadGateway, title: "خطا در ارتباط با سپیدار");
        }
        catch (TaskCanceledException)
        {
            return Results.Problem(detail: "مهلت فراخوانی سرویس سپیدار به پایان رسید.", statusCode: StatusCodes.Status504GatewayTimeout, title: "اتمام مهلت ارتباط");
        }
    }

    private static IResult RequirePostForRegister()
        => Results.BadRequest(new { message = "برای ثبت دستگاه از متد POST استفاده کنید." });
}
