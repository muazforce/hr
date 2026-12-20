using System.Text;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace socihr_backend.Startup;

public static class ServiceSetup
{
    private static readonly string[] AllowedOrigins =
    {
        "https://soci-hr.onrender.com",
        "https://socihr.onrender.com",
        "https://syaakiirr.onrender.com",
        "http://localhost:5173",
        "http://localhost:3000",
    };

    public static IServiceCollection AddSociHrAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtKey = Environment.GetEnvironmentVariable("JWT__Key")
            ?? Environment.GetEnvironmentVariable("JWT_KEY")
            ?? Environment.GetEnvironmentVariable("Jwt__Key")
            ?? configuration["Jwt:Key"];

        if (string.IsNullOrWhiteSpace(jwtKey))
            throw new InvalidOperationException(
                "JWT signing key is not configured. Set the 'JWT__Key' environment variable.");

        configuration["Jwt:Key"] = jwtKey;

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                };
            });
        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddSociHrRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<IpRateLimitOptions>(configuration.GetSection("IpRateLimit"));
        services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
        services.AddSingleton<IIpPolicyStore, MemoryCacheIpPolicyStore>();
        services.AddSingleton<IRateLimitCounterStore, MemoryCacheRateLimitCounterStore>();
        services.AddSingleton<IProcessingStrategy, AsyncKeyLockProcessingStrategy>();
        return services;
    }

    public static IServiceCollection AddSociHrCors(this IServiceCollection services)
    {
        services.AddCors(options =>
            options.AddPolicy("AllowFrontend", policy =>
                policy.WithOrigins(AllowedOrigins).AllowAnyHeader().AllowAnyMethod()));
        return services;
    }
}
