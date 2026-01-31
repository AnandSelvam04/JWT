using SuperMarketPOS.Api.Extensions;
using SuperMarketPOS.Infrastructure.Middleware;
using Serilog;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .Build())
    .CreateLogger();

try
{
    Log.Information("Starting SuperMarketPOS API application");

    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog to the logging pipeline
    builder.Host.UseSerilog();

    // Add services to the container.
    builder.Services.AddControllers();

    //Service Registration
    builder.Services
        .AddPersistence(builder.Configuration)
        .AddJwtAuthentication(builder.Configuration)
        .AddCorsPolicy()
        .AddSwaggerWithJwt()
        .AddApplicationServices();

    var app = builder.Build();

    // Add Serilog request logging
    //app.UseSerilogRequestLogging(options =>
    //{
    //    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    //    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    //    {
    //        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
    //        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
    //        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress);
    //        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].ToString());
    //    };
    //});

    // Configure the HTTP request pipeline.
    app.UseGlobalExceptionHandler();
    app.UseSuperMarketPOSSwagger();
    app.UseCorsPolicy();
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    Log.Information("SuperMarketPOS API application started successfully");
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
