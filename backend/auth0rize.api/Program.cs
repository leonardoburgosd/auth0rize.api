using Auth0rize.Api.Configuration;
using Auth0rize.Api.Filters;
using Auth0rize.Api.Middleware;
using Microsoft.AspNetCore.HttpOverrides;
using Auth0rize.Application.Services;
using FluentValidation;
using FluentValidation.AspNetCore;
using Serilog;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/sso-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
    .CreateLogger();

try
{
    builder.Host.UseSerilog();
    DatabaseConfiguration.ApplyDatabaseUrl(builder.Configuration);

    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ValidationFilter>();
    });
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddApplicationServices(builder.Configuration);
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddAuthorizationPolicies();
    builder.Services.AddSwaggerConfiguration();
    builder.Services.AddCorsConfiguration(builder.Configuration);
    builder.Services.AddRateLimiting(builder.Configuration);
    builder.Services.AddHealthChecks(builder.Configuration);

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Demo:Enabled"))
    {
        using var demoScope = app.Services.CreateScope();
        await demoScope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
        app.Logger.LogWarning("Demo mode enabled: demo accounts are seeded (see README).");
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    app.UseSwagger();
    app.UseSwaggerUI();

    // Render termina TLS en su proxy y envía X-Forwarded-Proto=https. Confiamos
    // en esos encabezados para que ASP.NET no crea que la petición es HTTP.
    // Se configura antes de HttpsRedirection/CORS para que el preflight OPTIONS
    // no reciba un 307 sin cabeceras CORS.
    var forwardedHeadersOptions = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
    };
    // Render corre detrás de un proxy con IP dinámica; confiamos en los headers
    // reenviados para que HTTPS/CORS se resuelvan correctamente.
    forwardedHeadersOptions.KnownIPNetworks.Clear();
    forwardedHeadersOptions.KnownProxies.Clear();
    app.UseForwardedHeaders(forwardedHeadersOptions);

    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }
    app.UseCors("CorsPolicy");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
