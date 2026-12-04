using Auth0rize.Application.Interfaces;
using Auth0rize.Application.Services;
using Auth0rize.Infrastructure.AI;
using Auth0rize.Infrastructure.Audit;
using Auth0rize.Infrastructure.Auth;
using Auth0rize.Infrastructure.Data;
using Auth0rize.Infrastructure.Email;
using Auth0rize.Infrastructure.MFA;
using Auth0rize.Infrastructure.Notifications;
using Auth0rize.Infrastructure.OIDC;
using Auth0rize.Infrastructure.Security;
using Auth0rize.Infrastructure.Storage;
using Auth0rize.Infrastructure.Updates;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using System.Text;
using System.Threading.RateLimiting;

namespace Auth0rize.Api.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient();
        services.AddSingleton<IPostgresConnectionFactory, PostgresConnectionFactory>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ITokenGenerationService, TokenGenerationService>();
        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<ICryptoService, AesCryptoService>();
        services.AddScoped<IMfaService, TotpService>();
        services.AddScoped<IMfaChallengeService, MfaChallengeService>();
        services.AddScoped<IEmailConfigService, EmailConfigService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IAiConfigService, AiConfigService>();
        services.AddScoped<IAiChatService, AiChatService>();
        services.AddScoped<IAiModelCatalogService, AiModelCatalogService>();
        services.AddScoped<IStorageConfigService, StorageConfigService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddSingleton<ILoginNotificationBroker, LoginNotificationBroker>();
        services.AddScoped<IOidcService, OidcService>();

        // Aviso de nuevas versiones publicadas en GitHub y aplicación de la actualización.
        services.AddOptions<UpdateOptions>()
            .Bind(configuration.GetSection(UpdateOptions.SectionName));
        services.AddSingleton<IUpdateSourceClient, UpdateSourceClient>();
        services.AddSingleton<ISystemUpdateService, SystemUpdateService>();
        services.AddHostedService<UpdateAvailabilityWorker>();

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssemblyContaining<Program>();
        services.AddFluentValidationAutoValidation();
        services.AddFluentValidationClientsideAdapters();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IApplicationAccessService, ApplicationAccessService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IDomainService, DomainService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IAdministratorService, AdministratorService>();
        services.AddScoped<ITransferService, TransferService>();
        services.AddScoped<IMfaApplicationService, MfaApplicationService>();
        services.AddScoped<ISsoService, SsoService>();
        services.AddScoped<IPublicSsoService, PublicSsoService>();
        services.AddScoped<DemoDataSeeder>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        services.AddScoped<INotificationQueryService, NotificationQueryService>();
        services.AddScoped<ISetupService, SetupService>();
        services.AddScoped<IOAuthApplicationService, OAuthApplicationService>();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var signingKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey not configured.");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = configuration["Jwt:Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            options.Events = new JwtBearerEvents
            {
                // EventSource (SSE) no permite enviar cabeceras: el token viaja en la query del stream.
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken) &&
                        context.HttpContext.Request.Path.StartsWithSegments("/api/v1/notification/logins/stream"))
                    {
                        context.Token = accessToken;
                    }

                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    if (context.Exception is SecurityTokenExpiredException)
                    {
                        context.Response.Headers.Add("X-Token-Expired", "true");
                    }
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        var permissions = new[]
        {
            "users.read", "users.create", "users.update", "users.delete",
            "roles.read", "roles.create", "roles.update", "roles.delete",
            "permissions.read",
            "domains.read", "domains.create", "domains.update", "domains.delete",
            "companies.read", "companies.create", "companies.update", "companies.delete",
            "applications.read", "applications.create", "applications.update", "applications.delete",
            "administrators.read", "administrators.create", "administrators.update", "administrators.delete",
            "transfers.read", "transfers.create", "transfers.accept", "transfers.reject", "transfers.cancel",
            "mfa.manage",
            "sso.read", "sso.update",
            "audit.read",
            "setup.manage",
            "admin.panel"
        };

        // Las notificaciones las consumen los usuarios del panel: el superadministrador ve todo y
        // el administrador solo los ingresos de los usuarios de sus dominios.
        services.AddAuthorization(options =>
        {
            options.AddPolicy("notifications.read", policy =>
            {
                policy.RequireAssertion(context =>
                    context.User.HasClaim(claim => claim.Type == "panel_access" && claim.Value == "true") ||
                    context.User.HasClaim(claim => claim.Type == "is_system_owner" && claim.Value == "true") ||
                    context.User.HasClaim(claim => claim.Type == "user_type" &&
                        string.Equals(claim.Value, "SUPERADMIN", StringComparison.OrdinalIgnoreCase)));
            });

            // El aviso de nuevas versiones lo ven todos los usuarios del panel.
            options.AddPolicy("system.updates", policy =>
            {
                policy.RequireAssertion(context =>
                    context.User.HasClaim(claim => claim.Type == "panel_access" && claim.Value == "true") ||
                    context.User.HasClaim(claim => claim.Type == "is_system_owner" && claim.Value == "true") ||
                    context.User.HasClaim(claim => claim.Type == "user_type" &&
                        string.Equals(claim.Value, "SUPERADMIN", StringComparison.OrdinalIgnoreCase)));
            });

            // Descargar y aplicar una actualización reinicia el servicio: solo el propietario.
            options.AddPolicy("system.updates.manage", policy =>
            {
                policy.RequireAssertion(context =>
                    context.User.HasClaim(claim => claim.Type == "is_system_owner" && claim.Value == "true") ||
                    context.User.HasClaim(claim => claim.Type == "user_type" &&
                        string.Equals(claim.Value, "SUPERADMIN", StringComparison.OrdinalIgnoreCase)));
            });
        });

        foreach (var permission in permissions)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(permission, policy =>
                {
                    policy.RequireClaim("permission", permission);
                });
            });
        }

        return services;
    }

    public static IServiceCollection AddCorsConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:3000" };

        var allowedMethods = configuration.GetSection("Cors:AllowedMethods").Get<string[]>()
            ?? new[] { "GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS" };

        var allowedHeaders = configuration.GetSection("Cors:AllowedHeaders").Get<string[]>()
            ?? new[] { "Content-Type", "Authorization", "X-Correlation-Id" };

        // Permitimos orígenes conocidos y cualquier subdominio de onrender.com /
        // localhost, para cubrir previews y despliegues con subdominio distinto
        // al configurado (Render asigna subdominios distintos si el nombre ya
        // está tomado). SetIsOriginAllowed mantiene AllowCredentials válido.
        services.AddCors(options =>
        {
            options.AddPolicy("CorsPolicy", builder =>
            {
                builder.SetIsOriginAllowed(origin =>
                {
                    if (string.IsNullOrWhiteSpace(origin)) return false;
                    if (allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) return true;
                    try
                    {
                        var uri = new Uri(origin);
                        var host = uri.Host;
                        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.Equals("127.0.0.1")) return true;
                        if (host.EndsWith(".onrender.com", StringComparison.OrdinalIgnoreCase)) return true;
                    }
                    catch { /* origin inválido */ }
                    return false;
                })
                    .WithMethods(allowedMethods)
                    .WithHeaders(allowedHeaders)
                    .WithExposedHeaders("X-Correlation-Id", "X-Token-Expired")
                    .AllowCredentials()
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
            });
        });

        return services;
    }

    public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue<int>("RateLimiting:PermitLimit", 100);
        var windowSeconds = configuration.GetValue<int>("RateLimiting:WindowSeconds", 60);
        var queueLimit = configuration.GetValue<int>("RateLimiting:QueueLimit", 10);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromSeconds(windowSeconds),
                        QueueLimit = queueLimit
                    }));
        });

        return services;
    }

    public static IServiceCollection AddHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Connection string 'Default' not found.");

        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "postgresql", tags: new[] { "ready", "db" });

        return services;
    }

    public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Auth0rize SSO API",
                Version = "v1",
                Description = "Auth0rize SSO/Auth System API"
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your JWT token",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}
