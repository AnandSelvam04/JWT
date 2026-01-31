using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SuperMarketPOS.Core.Constants;
using SuperMarketPOS.Infrastructure.Persistence;
using System.Text;

namespace SuperMarketPOS.Api.Extensions
{
    public static class ServiceCollectionExtension
    {
        public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
            return services;
        }

        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
        {
            var jwtSection = config.GetSection("Jwt");
            var issuer = jwtSection["Issuer"] ?? "SuperMarketPOS";
            var audience = jwtSection["Audience"] ?? "SuperMarketPOSUsers"; // Match AuthService fallback
            var secretRaw = jwtSection["Key"] ?? jwtSection["Secret"];

            if (string.IsNullOrWhiteSpace(secretRaw))
                throw new InvalidOperationException("JWT secret missing in configuration (Jwt:Key or Jwt:Secret)");

            var secret = secretRaw.Trim();
            byte[] keyBytes;

            try
            {
                keyBytes = Convert.FromBase64String(secret);
            }
            catch
            {
                keyBytes = Encoding.UTF8.GetBytes(secret);
            }

            if (keyBytes.Length * 8 <= 256)
                throw new InvalidOperationException($"JWT signing key too short: {keyBytes.Length * 8} bits. Minimum 256 bits required.");

            var key = new SymmetricSecurityKey(keyBytes);

            // Log JWT configuration for debugging using Serilog
            //Serilog.Log.Information("[JWT Config] Issuer: {Issuer}", issuer);
            //Serilog.Log.Information("[JWT Config] Audience: {Audience}", audience);
            //Serilog.Log.Information("[JWT Config] Key Length: {KeyLength} bits", keyBytes.Length * 8);

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = true; // Set to true in production with HTTPS
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = issuer,
                    ValidAudience = audience,
                    IssuerSigningKey = key,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };

                // Add event handlers for debugging JWT validation
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        Serilog.Log.Warning("[JWT] Authentication failed: {ExceptionMessage}", context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        Serilog.Log.Information("[JWT] Token validated successfully");
                        var claims = context.Principal?.Claims;
                        if (claims != null)
                        {
                            foreach (var claim in claims)
                            {
                                Serilog.Log.Information("[JWT] Claim: {ClaimType} = {ClaimValue}", claim.Type, claim.Value);
                            }
                        }
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        Serilog.Log.Warning("[JWT] Challenge: Error={Error}, Description={ErrorDescription}", 
                            context.Error ?? "none", context.ErrorDescription ?? "none");
                        return Task.CompletedTask;
                    },
                    OnMessageReceived = context =>
                    {
                        var token = context.Token;
                        if (!string.IsNullOrEmpty(token))
                        {
                            Serilog.Log.Information("[JWT] Token received (length: {TokenLength})", token.Length);
                        }
                        else
                        {
                            Serilog.Log.Warning("[JWT] No token received in Authorization header");
                        }
                        return Task.CompletedTask;
                    }
                };
            });

            services.AddAuthorization();
            //services.AddAuthorization(options =>
            //{
            //    options.AddPolicy("AdminOnly", policy =>
            //        policy.RequireRole(Roles.Admin));
            //});
            return services;
        }

        public static IServiceCollection AddCorsPolicy(this IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy("FrontendCors", policy =>
                {
                    policy.WithOrigins(
                            "http://localhost:4200",
                            "https://localhost:4200",
                            "https://localhost:7272"
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });
            return services;
        }
    }
}
