using System.IdentityModel.Tokens.Jwt;
using System.Text;
using JwtSecurityExtension.Core.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace JwtSecurityExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddJwtSecurityExtension(this IServiceCollection services, IConfiguration configuration)
    {
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
        JwtSecurityTokenHandler.DefaultOutboundClaimTypeMap.Clear();

        var options = new JwtSecurityOptions();
        configuration.GetSection("Jwt").Bind(options);
        var secret = configuration["JWT_SECRET"];
        if (!string.IsNullOrWhiteSpace(secret))
        {
            options.Secret = secret;
        }

        if (string.IsNullOrWhiteSpace(options.Secret))
        {
            throw new ArgumentException("JWT secret is not configured. Set JWT_SECRET environment variable (preferred) or Jwt:Secret in appsettings.json.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Secret));

        services
            .AddAuthentication(authOptions =>
            {
                authOptions.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                authOptions.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(jwtOptions =>
            {
                jwtOptions.MapInboundClaims = false; // Keep original claim names (role, scope, etc.)
                jwtOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    RoleClaimType = "role",
                    NameClaimType = "sub"
                };
            });

        return services;
    }
}
