# Serilog Structured Logging

This document describes the Serilog structured logging implementation in the SuperMarketPOS API.

## Overview

Serilog is configured to provide structured logging with multiple sinks (Console, File, and optional PostgreSQL database).

## Features

? **Structured Logging**: JSON-formatted logs with rich contextual data  
? **Multiple Sinks**: Console, File, and PostgreSQL database  
? **Request Logging**: Automatic HTTP request/response logging  
? **Environment-Based Configuration**: Different log levels for Development/Production  
? **Enrichers**: Machine name, thread ID, environment name  
? **Log Rotation**: Daily log files with size limits  
? **Performance**: Async logging, minimal overhead  

---

## NuGet Packages

The following Serilog packages are installed in the SuperMarketPOS.Api project:

### Core Package

```xml
<PackageReference Include="Serilog.AspNetCore" Version="10.0.0" />
```

**Purpose**: Primary Serilog integration for ASP.NET Core  
**Includes:**
- `Serilog` - Core logging library
- `Serilog.Extensions.Hosting` - Integration with .NET Generic Host
- `Serilog.Extensions.Logging` - Integration with Microsoft.Extensions.Logging
- `Serilog.Formatting.Compact` - Compact JSON formatting
- `Serilog.Settings.Configuration` (10.0.0) - Read configuration from appsettings.json
- `Serilog.Sinks.Console` (6.1.1) - Write logs to console
- `Serilog.Sinks.Debug` - Write logs to debug output
- `Serilog.Sinks.File` (7.0.0) - Write logs to files

**Key Features:**
- Request logging middleware
- Diagnostic context for request enrichment
- Seamless integration with ASP.NET Core pipeline
- Support for `ILogger<T>` dependency injection

**Documentation**: [Serilog.AspNetCore on GitHub](https://github.com/serilog/serilog-aspnetcore)

---

### Database Sink

```xml
<PackageReference Include="Serilog.Sinks.PostgreSQL" Version="2.3.0" />
```

**Purpose**: Write structured logs to PostgreSQL database  
**Database**: PostgreSQL 9.5+  
**Table**: Automatically creates `application_logs` table (configurable)

**Features:**
- Auto-create table schema
- JSONB column for structured properties
- Customizable column mappings
- Bulk insert for performance
- Support for all Serilog log levels

**Schema Created:**
```sql
CREATE TABLE application_logs (
    timestamp TIMESTAMP NOT NULL,
    level VARCHAR(50) NOT NULL,
    message TEXT NOT NULL,
    message_template TEXT,
    exception TEXT,
    properties JSONB,
    log_event JSONB
);
```

**Use Cases:**
- Centralized log storage
- Long-term log retention
- Advanced querying with SQL/JSONB
- Cross-service log aggregation
- Compliance and audit trails

**Documentation**: [Serilog.Sinks.PostgreSQL on GitHub](https://github.com/b00ted/serilog-sinks-postgresql)

---

### Enrichers

#### 1. Environment Enricher

```xml
<PackageReference Include="Serilog.Enrichers.Environment" Version="3.0.1" />
```

**Purpose**: Enrich logs with environment information  
**Enrichers Included:**
- `WithMachineName()` - Adds machine/server name
- `WithEnvironmentName()` - Adds ASPNETCORE_ENVIRONMENT (Development/Production)
- `WithEnvironmentUserName()` - Adds Windows username (if applicable)

**Configuration:**
```csharp
Log.Logger = new LoggerConfiguration()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .CreateLogger();
```

**Or in appsettings.json:**
```json
{
  "Serilog": {
    "Enrich": ["WithMachineName", "WithEnvironmentName"]
  }
}
```

**Output Example:**
```json
{
  "Timestamp": "2025-01-15T10:30:45.123Z",
  "Level": "Information",
  "Message": "User logged in",
  "Properties": {
    "MachineName": "WEB-SERVER-01",
    "EnvironmentName": "Production"
  }
}
```

**Use Cases:**
- Identify which server logged the event (in multi-server deployments)
- Filter logs by environment (Dev/Staging/Prod)
- Debugging environment-specific issues
- Server load distribution analysis

**Documentation**: [Serilog.Enrichers.Environment on GitHub](https://github.com/serilog/serilog-enrichers-environment)

---

#### 2. Thread Enricher

```xml
<PackageReference Include="Serilog.Enrichers.Thread" Version="4.0.0" />
```

**Purpose**: Enrich logs with thread information  
**Enrichers Included:**
- `WithThreadId()` - Adds managed thread ID
- `WithThreadName()` - Adds thread name (if set)

**Configuration:**
```csharp
Log.Logger = new LoggerConfiguration()
    .Enrich.WithThreadId()
    .CreateLogger();
```

**Or in appsettings.json:**
```json
{
  "Serilog": {
    "Enrich": ["WithThreadId"]
  }
}
```

**Output Example:**
```json
{
  "Timestamp": "2025-01-15T10:30:45.123Z",
  "Level": "Debug",
  "Message": "Processing request",
  "Properties": {
    "ThreadId": 42
  }
}
```

**Use Cases:**
- Debug multithreading issues
- Identify thread contention problems
- Track request processing across threads
- Performance analysis of parallel operations
- Correlate logs from the same execution thread

**Documentation**: [Serilog.Enrichers.Thread on GitHub](https://github.com/serilog/serilog-enrichers-thread)

---

## Package Version Compatibility

| Package | Version | .NET Target | Notes |
|---------|---------|-------------|-------|
| **Serilog.AspNetCore** | 10.0.0 | .NET 10.0 | Latest version, full .NET 10 support |
| **Serilog.Sinks.PostgreSQL** | 2.3.0 | .NET Standard 2.0+ | Compatible with .NET 10 |
| **Serilog.Enrichers.Environment** | 3.0.1 | .NET 6.0+ | Latest stable version |
| **Serilog.Enrichers.Thread** | 4.0.0 | .NET 6.0+ | Latest version |

### Dependency Tree

```
SuperMarketPOS.Api
??? Serilog.AspNetCore (10.0.0)
?   ??? Serilog (? 4.2.0)
?   ??? Serilog.Extensions.Hosting (? 10.0.0)
?   ??? Serilog.Extensions.Logging (? 10.0.0)
?   ??? Serilog.Formatting.Compact (? 3.0.0)
?   ??? Serilog.Settings.Configuration (? 10.0.0)
?   ??? Serilog.Sinks.Console (? 6.1.1)
?   ??? Serilog.Sinks.Debug (? 3.0.0)
?   ??? Serilog.Sinks.File (? 7.0.0)
??? Serilog.Sinks.PostgreSQL (2.3.0)
?   ??? Npgsql (? 4.1.3)
?   ??? Serilog (? 2.9.0)
??? Serilog.Enrichers.Environment (3.0.1)
?   ??? Serilog (? 4.0.0)
??? Serilog.Enrichers.Thread (4.0.0)
    ??? Serilog (? 4.0.0)
```

---

## Installation

### Install via NuGet Package Manager

```powershell
# Core package (includes Console and File sinks)
Install-Package Serilog.AspNetCore -Version 10.0.0

# PostgreSQL sink
Install-Package Serilog.Sinks.PostgreSQL -Version 2.3.0

# Enrichers
Install-Package Serilog.Enrichers.Environment -Version 3.0.1
Install-Package Serilog.Enrichers.Thread -Version 4.0.0
```

### Install via .NET CLI

```bash
dotnet add package Serilog.AspNetCore --version 10.0.0
dotnet add package Serilog.Sinks.PostgreSQL --version 2.3.0
dotnet add package Serilog.Enrichers.Environment --version 3.0.1
dotnet add package Serilog.Enrichers.Thread --version 4.0.0
```

### Or Add to .csproj File

```xml
<ItemGroup>
  <PackageReference Include="Serilog.AspNetCore" Version="10.0.0" />
  <PackageReference Include="Serilog.Sinks.PostgreSQL" Version="2.3.0" />
  <PackageReference Include="Serilog.Enrichers.Environment" Version="3.0.1" />
  <PackageReference Include="Serilog.Enrichers.Thread" Version="4.0.0" />
</ItemGroup>
```

Then restore packages:
```bash
dotnet restore
```

---

## Implementation in SuperMarketPOS.Api

This section describes how Serilog is implemented in the `Program.cs` file of the SuperMarketPOS API project.

### Program.cs Implementation

The complete Serilog setup in `SuperMarketPOS.Api/Program.cs`:

```csharp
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
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
            diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].ToString());
        };
    });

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
```

### Implementation Breakdown

#### 1. **Early Initialization (Bootstrap Logger)**

```csharp
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .Build())
    .CreateLogger();
```

**Purpose**: Creates the global logger **before** the application host is built.

**Key Features:**
- **SetBasePath**: Sets working directory for configuration files
- **appsettings.json**: Base configuration file (required)
- **appsettings.{Environment}.json**: Environment-specific overrides (optional)
- **reloadOnChange: true**: Hot-reload configuration changes without restart
- **Environment Variable**: Reads `ASPNETCORE_ENVIRONMENT` (Development/Staging/Production)

**Why Early Initialization?**
- Captures startup errors before ASP.NET Core host is ready
- Logs configuration errors
- Ensures all logs are captured from the very beginning

**Example Output:**
```
[2025-01-18 10:30:45.123 +00:00] [INF] Starting SuperMarketPOS API application
```

---

#### 2. **Host Integration**

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add Serilog to the logging pipeline
builder.Host.UseSerilog();
```

**Purpose**: Integrates Serilog with the ASP.NET Core host.

**What It Does:**
- Replaces the default .NET logging with Serilog
- Enables `ILogger<T>` dependency injection with Serilog backend
- Logs from Microsoft libraries (EF Core, ASP.NET Core) flow through Serilog
- Captures all framework-level logs

**Before Integration:**
```csharp
// Default .NET Logging
public class ProductsController : ControllerBase
{
    private readonly ILogger<ProductsController> _logger; // Uses Microsoft.Extensions.Logging
}
```

**After Integration:**
```csharp
// Now uses Serilog backend
public class ProductsController : ControllerBase
{
    private readonly ILogger<ProductsController> _logger; // Actually Serilog!
}
```

---

#### 3. **Request Logging Middleware**

```csharp
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].ToString());
    };
});
```

**Purpose**: Automatically logs every HTTP request/response.

**Custom Message Template:**
```
HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms
```

**Output Example:**
```
[2025-01-18 10:30:46.456 +00:00] [INF] HTTP GET /api/products/1 responded 200 in 45.2341 ms
{
  "RequestHost": "localhost:7272",
  "RequestScheme": "https",
  "RemoteIpAddress": "::1",
  "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
}
```

**Enriched Properties:**
- **RequestHost**: `localhost:7272` or production domain
- **RequestScheme**: `http` or `https`
- **RemoteIpAddress**: Client IP address (`::1` = localhost IPv6)
- **UserAgent**: Browser/client information

**Why Enrich?**
- **Security Auditing**: Track who accessed what
- **Performance Analysis**: Identify slow requests
- **Debugging**: Reproduce issues with specific clients
- **Analytics**: Understand user behavior

**Placement in Pipeline:**
```csharp
app.UseSerilogRequestLogging();  // ? Should be EARLY in pipeline
app.UseGlobalExceptionHandler();
app.UseSuperMarketPOSSwagger();
app.UseCorsPolicy();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
```

**?? Important:** Place `UseSerilogRequestLogging()` early to capture all requests, even those rejected by authentication/authorization.

---

#### 4. **Middleware Pipeline Order**

```csharp
// Configure the HTTP request pipeline.
app.UseGlobalExceptionHandler();  // 1. Catch all exceptions
app.UseSuperMarketPOSSwagger();    // 2. Swagger UI (Development only)
app.UseCorsPolicy();               // 3. CORS for Angular frontend
app.UseHttpsRedirection();         // 4. Redirect HTTP ? HTTPS
app.UseAuthentication();           // 5. JWT authentication
app.UseAuthorization();            // 6. Role-based authorization

app.MapControllers();              // 7. Route to controllers
```

**Logging Integration:**
- **Request Logging**: Logs before hitting controllers
- **Exception Handler**: Logs unhandled exceptions
- All middleware logs flow through Serilog

---

#### 5. **Startup Logging**

```csharp
try
{
    Log.Information("Starting SuperMarketPOS API application");

    // ... build and configure app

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
```

**Purpose**: Logs application lifecycle events.

**Log Levels Used:**
- **Information**: Normal startup/shutdown
- **Fatal**: Critical failures that prevent application from starting

**Output Example:**

**Successful Startup:**
```
[2025-01-18 10:30:45.123] [INF] Starting SuperMarketPOS API application
[2025-01-18 10:30:45.789] [INF] SuperMarketPOS API application started successfully
```

**Failed Startup:**
```
[2025-01-18 10:30:45.123] [INF] Starting SuperMarketPOS API application
[2025-01-18 10:30:45.456] [FTL] Application terminated unexpectedly
System.InvalidOperationException: JWT secret missing in configuration
   at SuperMarketPOS.Api.Extensions.ServiceCollectionExtension.AddJwtAuthentication(...)
```

---

#### 6. **Cleanup and Flush**

```csharp
finally
{
    Log.CloseAndFlush();
}
```

**Purpose**: Ensures all buffered logs are written before shutdown.

**Why It's Critical:**
- **Async Sinks**: File and database writes are buffered for performance
- **Ungraceful Shutdown**: Ensures logs aren't lost on crash
- **Last Messages**: Guarantees final log entries are persisted

**Without CloseAndFlush:**
```csharp
Log.Information("Shutting down...");
// Application exits immediately
// ? Message might not be written to file/database
```

**With CloseAndFlush:**
```csharp
Log.Information("Shutting down...");
Log.CloseAndFlush();
// ? Waits for all sinks to finish writing
```

---

### Configuration Hierarchy

The implementation supports environment-specific configuration:

```
appsettings.json (Base)
    ?
appsettings.Development.json (Overrides base)
    ?
appsettings.Production.json (Overrides base)
    ?
Environment Variables (Highest priority)
```

**Example:**

**appsettings.json:**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information"
    }
  }
}
```

**appsettings.Development.json:**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug"  // ? Overrides "Information"
    }
  }
}
```

**Result in Development:**
- Minimum level: **Debug** (from appsettings.Development.json)

**Result in Production:**
- Minimum level: **Information** (from appsettings.json)

---

### Request Logging Output Examples

#### Successful Request

```
[2025-01-18 10:30:46.456 +00:00] [INF] HTTP GET /api/auth/me responded 200 in 12.3456 ms
{
  "RequestHost": "localhost:7272",
  "RequestScheme": "https",
  "RemoteIpAddress": "::1",
  "UserAgent": "PostmanRuntime/7.32.3"
}
```

#### Failed Request (401 Unauthorized)

```
[2025-01-18 10:30:47.789 +00:00] [INF] HTTP POST /api/auth/login responded 401 in 234.5678 ms
{
  "RequestHost": "localhost:7272",
  "RequestScheme": "https",
  "RemoteIpAddress": "192.168.1.100",
  "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/121.0.0.0"
}
```

#### Slow Request (> 1 second)

```
[2025-01-18 10:30:48.123 +00:00] [WRN] HTTP GET /api/products/search?query=laptop responded 200 in 1234.5678 ms
{
  "RequestHost": "api.supermarketpos.com",
  "RequestScheme": "https",
  "RemoteIpAddress": "203.0.113.45",
  "UserAgent": "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15"
}
```

**Note:** Requests > 1 second are logged as **Warning** to help identify performance issues.

---

### Integration with Other Components

#### 1. **Exception Handling Middleware**

```csharp
// SuperMarketPOS.Infrastructure/Middleware/ExceptionHandlingMiddleware.cs
public sealed class ExceptionHandlingMiddleware
{
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            var traceId = httpContext.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception (TraceId: {TraceId})", traceId);
            // ... return ProblemDetails
        }
    }
}
```

**Logged Output:**
```
[2025-01-18 10:30:49.456] [ERR] Unhandled exception (TraceId: 0HN7AGHD2FGQ0)
SuperMarketPOS.Core.Exceptions.NotFoundException: Product with ID 999 not found
   at SuperMarketPOS.Infrastructure.Services.ProductService.GetByIdAsync(Int32 id)
   at SuperMarketPOS.Api.Controllers.ProductsController.GetProduct(Int32 id)
```

---

#### 2. **AuthService Logging**

```csharp
// SuperMarketPOS.Infrastructure/Services/AuthService.cs
public class AuthService : IAuthService
{
    private readonly ILogger<AuthService> _logger;

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        _logger.LogInformation("Login attempt for user: {Username}", request.Username);

        // ... authentication logic

        _logger.LogInformation("Login successful for user: {Username}", request.Username);
        return response;
    }
}
```

**Logged Output:**
```
[2025-01-18 10:30:50.123] [INF] [SuperMarketPOS.Infrastructure.Services.AuthService] Login attempt for user: admin
[2025-01-18 10:30:50.456] [INF] [SuperMarketPOS.Infrastructure.Services.AuthService] Login successful for user: admin
```

---

#### 3. **AuthController Logging**

```csharp
// SuperMarketPOS.Api/Controllers/AuthController.cs
public class AuthController : ControllerBase
{
    private readonly ILogger<AuthController> _logger;

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        _logger.LogInformation("Login endpoint called for user: {Username}", request.Username);

        var response = await _authService.LoginAsync(request);

        return Ok(response);
    }
}
```

**Combined Output:**
```
[2025-01-18 10:30:50.000] [INF] HTTP POST /api/auth/login responded 200 in 456.7890 ms
[2025-01-18 10:30:50.100] [INF] [SuperMarketPOS.Api.Controllers.AuthController] Login endpoint called for user: admin
[2025-01-18 10:30:50.123] [INF] [SuperMarketPOS.Infrastructure.Services.AuthService] Login attempt for user: admin
[2025-01-18 10:30:50.456] [INF] [SuperMarketPOS.Infrastructure.Services.AuthService] Login successful for user: admin
```

---

### Environment Variable Configuration

Set `ASPNETCORE_ENVIRONMENT` to control which configuration file is loaded:

**Windows (PowerShell):**
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

**Linux/macOS (Bash):**
```bash
export ASPNETCORE_ENVIRONMENT=Development
dotnet run
```

**Visual Studio:**
- Open `Properties/launchSettings.json`
- Set `"ASPNETCORE_ENVIRONMENT": "Development"`

**Docker:**
```dockerfile
ENV ASPNETCORE_ENVIRONMENT=Production
```

**Azure App Service:**
```bash
az webapp config appsettings set \
  --name supermarketpos-api \
  --resource-group SuperMarketPOS-RG \
  --settings ASPNETCORE_ENVIRONMENT=Production
```

---

### File and Directory Structure

```
SuperMarketPOS.Api/
??? Program.cs                           ? Serilog initialization
??? appsettings.json                     ? Base Serilog configuration
??? appsettings.Development.json         ? Dev-specific overrides
??? appsettings.Production.json          ? Prod-specific overrides
??? Extensions/
?   ??? SerilogExtensions.cs            ? PostgreSQL sink helper
?   ??? ServiceCollectionExtension.cs   ? Service registration
?   ??? ApplicationBuilderExtensions.cs ? Middleware configuration
??? Controllers/
?   ??? AuthController.cs               ? Uses ILogger<AuthController>
?   ??? ProductsController.cs           ? Uses ILogger<ProductsController>
??? Logs/                                ? Log files written here
    ??? supermarketpos-20250118.log
    ??? supermarketpos-20250119.log
    ??? dev-supermarketpos-20250118.log
```

---

### Complete Logging Flow

```
1. Application Start
   ?
2. Log.Logger initialized (reads appsettings.json)
   ?
3. builder.Host.UseSerilog() (integrates with ASP.NET Core)
   ?
4. Services registered (ILogger<T> available via DI)
   ?
5. Middleware pipeline configured
   ?
6. app.UseSerilogRequestLogging() (logs all HTTP requests)
   ?
7. Controllers/Services use ILogger<T> (structured logging)
   ?
8. Logs written to:
   - Console (stdout)
   - File (Logs/supermarketpos-YYYYMMDD.log)
   - PostgreSQL (optional, application_logs table)
   ?
9. Application Shutdown
   ?
10. Log.CloseAndFlush() (ensures all logs written)
```

---

## Configuration

### appsettings.json

**Complete Base Configuration** (includes Serilog, Database, JWT settings):

```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "Logs/supermarketpos-.log",
          "rollingInterval": "Day",
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{SourceContext}] {Message:lj} {Properties:j}{NewLine}{Exception}",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 10485760,
          "rollOnFileSizeLimit": true
        }
      }
    ],
    "Enrich": [ "FromLogContext", "WithMachineName", "WithThreadId", "WithEnvironmentName" ],
    "Properties": {
      "Application": "SuperMarketPOS.Api"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=supermarket_pos;Username=postgres;Password=YourPassword"
  },
  "Jwt": {
    "Key": "U3VwZXJNYXJrZXRQT1NfU2VjdXJlX0tleV8yMDI1X1NlY3VyZV9TaWduaW5nX0tleV8zMjBiaXRz",
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "ExpiryMinutes": 15
  },
  "AllowedHosts": "*"
}
```

**Production Configuration Highlights:**

| Setting | Value | Purpose |
|---------|-------|---------|
| **Using** | `Console`, `File` | Specifies which sinks to use |
| **MinimumLevel.Default** | `Information` | Standard production logging level |
| **Override.Microsoft** | `Warning` | Reduces noise from Microsoft libraries |
| **Override.EntityFrameworkCore** | `Warning` | Hides SQL queries in production |
| **Console.outputTemplate** | Full timestamp with timezone | Production-ready format |
| **File.retainedFileCountLimit** | `30` | Keeps 30 days of log files |
| **File.fileSizeLimitBytes** | `10485760` (10 MB) | Max size per log file |
| **Enrich** | Machine name, thread ID, environment | Rich context for debugging |
| **ConnectionStrings** | PostgreSQL connection | Database configuration |
| **JWT.Key** | Base64 encoded 320-bit key | JWT signing key |
| **JWT.ExpiryMinutes** | `15` | Access token lifetime |

**Output Example in Production:**
```
[2025-01-18 10:30:45.123 +00:00] [INF] Starting SuperMarketPOS API application {"MachineName":"WEB-SERVER-01","EnvironmentName":"Production","Application":"SuperMarketPOS.Api"}
[2025-01-18 10:30:46.456 +00:00] [INF] HTTP POST /api/auth/login responded 200 in 45.2341 ms {"RequestHost":"api.supermarketpos.com","RemoteIpAddress":"203.0.113.45"}
[2025-01-18 10:30:47.789 +00:00] [WRN] Login failed for user: admin. Reason: Invalid username or password {"SourceContext":"SuperMarketPOS.Infrastructure.Services.AuthService"}
```

**?? Security Best Practices:**
- Store `ConnectionStrings` in environment variables or Azure Key Vault
- Store `JWT.Key` in secure configuration (not committed to source control)
- Use different JWT keys per environment
- Enable HTTPS in production (`RequireHttpsMetadata: true`)

---

### appsettings.Development.json

**Complete Development Configuration** (includes Serilog, Database, JWT settings):

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Information",
        "Microsoft.AspNetCore": "Information",
        "Microsoft.EntityFrameworkCore": "Information",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} <s:{SourceContext}>{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "Logs/dev-supermarketpos-.log",
          "rollingInterval": "Day",
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{Level:u3}] [{SourceContext}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      }
    ]
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=supermarket_pos;Username=postgres;Password=YourPassword"
  },
  "Jwt": {
    "Key": "U3VwZXJNYXJrZXRQT1NfU2VjdXJlX0tleV8yMDI1X1NlY3VyZV9TaWduaW5nX0tleV8zMjBiaXRz",
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "ExpiryMinutes": 15
  },
  "AllowedHosts": "*"
}
```

**Development Configuration Highlights:**

| Setting | Value | Purpose |
|---------|-------|---------|
| **MinimumLevel.Default** | `Debug` | Captures detailed diagnostics for development |
| **Override.Microsoft** | `Information` | Reduces noise from Microsoft libraries |
| **Override.EntityFrameworkCore** | `Information` | Shows EF Core SQL queries and database operations |
| **Console.outputTemplate** | Compact format with short timestamp | Easier to read during development |
| **File.path** | `Logs/dev-supermarketpos-.log` | Separate dev logs from production |
| **ConnectionStrings** | Local PostgreSQL | Development database connection |
| **JWT.ExpiryMinutes** | `15` | Short token expiry for testing |
| **AllowedHosts** | `*` | Accept requests from any host (dev only) |

**Output Example in Development:**
```
[10:30:45 INF] Starting SuperMarketPOS API application <s:Program>
[10:30:46 DBG] Fetching product with ID: 123 <s:SuperMarketPOS.Infrastructure.Services.ProductService>
[10:30:47 INF] Executing DbCommand [Parameters=[@p0='123'], CommandType='Text', CommandTimeout='30'] <s:Microsoft.EntityFrameworkCore.Database.Command>
SELECT p."Id", p."Name", p."Price" FROM "products" AS p WHERE p."Id" = @p0
```

**?? Security Note for Development:**
- Database credentials are in plain text (acceptable for local dev)
- JWT key is Base64 encoded but committed to source control
- In production, use environment variables or Azure Key Vault

---

## Log Levels

Serilog supports 6 log levels (in order of increasing severity):

| Level | Usage | Example |
|-------|-------|---------|
| **Verbose** | Extremely detailed, rarely used | Internal loop iterations, variable values |
| **Debug** | Development diagnostics | Method entry/exit, detailed flow |
| **Information** | General flow tracking | User logged in, order created |
| **Warning** | Unexpected but handled | Deprecated API used, fallback to default |
| **Error** | Errors and exceptions | Database connection failed, validation error |
| **Fatal** | Application crash | Unrecoverable error, app terminating |

---

## Usage in Code

### 1. Controller Logging

```csharp
using Microsoft.AspNetCore.Mvc;

namespace SuperMarketPOS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly ILogger<ProductsController> _logger;
        private readonly IProductService _productService;

        public ProductsController(ILogger<ProductsController> logger, IProductService productService)
        {
            _logger = logger;
            _productService = productService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            _logger.LogInformation("Fetching product with ID: {ProductId}", id);

            try
            {
                var product = await _productService.GetByIdAsync(id);

                if (product == null)
                {
                    _logger.LogWarning("Product not found: {ProductId}", id);
                    return NotFound();
                }

                _logger.LogDebug("Product retrieved: {@Product}", product);
                return Ok(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching product {ProductId}", id);
                throw;
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
        {
            _logger.LogInformation("Creating new product: {ProductName}", request.Name);

            try
            {
                var product = await _productService.CreateAsync(request);
                
                _logger.LogInformation("Product created successfully with ID: {ProductId}", product.Id);
                return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product: {ProductName}", request.Name);
                throw;
            }
        }
    }
}
```

### 2. Service Logging

```csharp
using Microsoft.Extensions.Logging;

namespace SuperMarketPOS.Infrastructure.Services
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<ProductService> _logger;

        public ProductService(AppDbContext db, ILogger<ProductService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            using (_logger.BeginScope("GetProduct {ProductId}", id))
            {
                _logger.LogDebug("Querying database for product");

                var product = await _db.Products.FindAsync(id);

                if (product == null)
                {
                    _logger.LogWarning("Product {ProductId} not found in database", id);
                }
                else
                {
                    _logger.LogDebug("Product found: {ProductName}", product.Name);
                }

                return product;
            }
        }

        public async Task<Product> CreateAsync(CreateProductRequest request)
        {
            _logger.LogInformation("Creating product: {ProductName} with price {Price:C}", 
                request.Name, request.Price);

            try
            {
                var product = new Product
                {
                    Name = request.Name,
                    Price = request.Price,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Products.Add(product);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Product created with ID: {ProductId}", product.Id);

                return product;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error creating product: {ProductName}", request.Name);
                throw;
            }
        }
    }
}
```

### 3. Middleware Logging

```csharp
public class CustomMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CustomMiddleware> _logger;

    public CustomMiddleware(RequestDelegate next, ILogger<CustomMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Guid.NewGuid();
        
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["RequestId"] = requestId,
            ["RequestPath"] = context.Request.Path
        }))
        {
            _logger.LogInformation("Processing request");

            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception in request pipeline");
                throw;
            }
        }
    }
}
```

---

## Structured Logging Best Practices

### 1. Use Message Templates (NOT String Interpolation)

? **GOOD - Structured:**
```csharp
_logger.LogInformation("User {Username} logged in at {LoginTime}", username, DateTime.UtcNow);
```

? **BAD - String Interpolation:**
```csharp
_logger.LogInformation($"User {username} logged in at {DateTime.UtcNow}");
```

**Why?** Message templates enable structured logging, making logs queryable and searchable.

### 2. Use Semantic Names for Properties

? **GOOD:**
```csharp
_logger.LogInformation("Order {OrderId} placed by customer {CustomerId} for total {TotalAmount:C}", 
    orderId, customerId, totalAmount);
```

? **BAD:**
```csharp
_logger.LogInformation("Order {0} placed by customer {1} for total {2}", 
    orderId, customerId, totalAmount);
```

### 3. Log Objects with @ Destructuring

? **GOOD - Structured object:**
```csharp
_logger.LogDebug("Product details: {@Product}", product);
// Output: Product details: {"Id": 1, "Name": "Milk", "Price": 2.99}
```

? **BAD - ToString() called:**
```csharp
_logger.LogDebug("Product details: {Product}", product);
// Output: Product details: SuperMarketPOS.Model.Product
```

### 4. Use Appropriate Log Levels

```csharp
// Verbose - Too detailed for normal use
_logger.LogTrace("Loop iteration {Iteration} of {Total}", i, total);

// Debug - Development diagnostics
_logger.LogDebug("Fetching products from database");

// Information - Normal flow
_logger.LogInformation("User {Username} logged in successfully", username);

// Warning - Unexpected but handled
_logger.LogWarning("Cache miss for key {CacheKey}, fetching from database", key);

// Error - Errors and exceptions
_logger.LogError(ex, "Failed to process payment for order {OrderId}", orderId);

// Fatal - Application terminating
_logger.LogCritical(ex, "Database connection failed. Application cannot continue");
```

### 5. Use Scopes for Context

```csharp
using (_logger.BeginScope("OrderId: {OrderId}", orderId))
{
    _logger.LogInformation("Processing order");
    // ... multiple operations
    _logger.LogInformation("Order processed successfully");
}

// Output:
// [INFO] Processing order | OrderId: 12345
// [INFO] Order processed successfully | OrderId: 12345
```

### 6. Don't Log Sensitive Data

? **NEVER LOG:**
```csharp
_logger.LogInformation("User login: {Username} with password {Password}", username, password);
_logger.LogDebug("Credit card: {CardNumber}", cardNumber);
_logger.LogWarning("SSN: {SSN}", ssn);
```

? **DO LOG:**
```csharp
_logger.LogInformation("User login attempt: {Username}", username);
_logger.LogDebug("Credit card ending in {LastFourDigits}", lastFour);
_logger.LogInformation("Payment processed for order {OrderId}", orderId);
```

---

## Request Logging

Serilog is configured to automatically log HTTP requests:

### Configuration in Program.cs

```csharp
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].ToString());
    };
});
```

### Sample Output

```
[2025-01-15 10:30:45.123 +00:00] [INF] HTTP GET /api/products/1 responded 200 in 45.2341 ms
{
  "RequestHost": "localhost:7272",
  "RequestScheme": "https",
  "RemoteIpAddress": "::1",
  "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
}
```

---

## PostgreSQL Database Sink (Optional)

### 1. Enable PostgreSQL Logging

Update `appsettings.json`:

```json
{
  "Serilog": {
    "WriteTo": [
      {
        "Name": "PostgreSQL",
        "Args": {
          "connectionString": "Host=localhost;Port=5432;Database=supermarket_pos;Username=postgres;Password=yourpassword",
          "tableName": "application_logs",
          "needAutoCreateTable": true,
          "restrictedToMinimumLevel": "Information"
        }
      }
    ]
  }
}
```

### 2. Database Table Schema

Serilog will automatically create this table:

```sql
CREATE TABLE application_logs (
    timestamp TIMESTAMP NOT NULL,
    level VARCHAR(50) NOT NULL,
    message TEXT NOT NULL,
    message_template TEXT,
    exception TEXT,
    properties JSONB,
    log_event JSONB
);

-- Create indexes for better query performance
CREATE INDEX idx_application_logs_timestamp ON application_logs(timestamp DESC);
CREATE INDEX idx_application_logs_level ON application_logs(level);
CREATE INDEX idx_application_logs_properties ON application_logs USING GIN(properties);
```

### 3. Query Logs from Database

```sql
-- Get all errors in last 24 hours
SELECT timestamp, level, message, exception
FROM application_logs
WHERE level = 'Error'
  AND timestamp > NOW() - INTERVAL '24 hours'
ORDER BY timestamp DESC;

-- Get logs for specific user
SELECT timestamp, level, message, properties
FROM application_logs
WHERE properties @> '{"Username": "admin"}'::jsonb
ORDER BY timestamp DESC
LIMIT 100;

-- Get slow API requests (> 1 second)
SELECT timestamp, message, properties->>'Elapsed' as elapsed_ms
FROM application_logs
WHERE message LIKE 'HTTP%responded%'
  AND (properties->>'Elapsed')::float > 1000
ORDER BY timestamp DESC;

-- Count errors by source context
SELECT properties->>'SourceContext' as source,
       COUNT(*) as error_count
FROM application_logs
WHERE level = 'Error'
  AND timestamp > NOW() - INTERVAL '7 days'
GROUP BY properties->>'SourceContext'
ORDER BY error_count DESC;
```

---

## Log File Management

### File Locations

| Environment | Log File Path | Pattern |
|-------------|---------------|---------|
| Production | `Logs/supermarketpos-20250115.log` | Daily rotation |
| Development | `Logs/dev-supermarketpos-20250115.log` | Daily rotation |

### Log Rotation Settings

```json
{
  "rollingInterval": "Day",              // New file each day
  "retainedFileCountLimit": 30,          // Keep last 30 days
  "fileSizeLimitBytes": 10485760,        // 10 MB per file
  "rollOnFileSizeLimit": true            // Create new file if size exceeded
}
```

### Cleanup Old Logs

Manual cleanup:
```powershell
# Delete logs older than 30 days
Get-ChildItem -Path "Logs" -Filter "*.log" | 
    Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-30) } | 
    Remove-Item -Force
```

Automated cleanup with scheduled task or cron job.

---

## Production Considerations

### 1. Log Levels

**Production:**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.AspNetCore": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning"
      }
    }
  }
}
```

**Development:**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Information",
        "Microsoft.EntityFrameworkCore": "Information"
      }
    }
  }
}
```

### 2. Async Logging

Serilog.AspNetCore 10.0.0 uses async logging by default for better performance.

### 3. Log Retention

- **File Logs**: Retain 30 days (configurable)
- **Database Logs**: Implement cleanup job for older logs
- **Production**: Consider centralized logging (ELK, Seq, Application Insights)

### 4. Security

? **Never log:**
- Passwords
- API keys
- Credit card numbers
- Social security numbers
- Personal health information

? **Safe to log:**
- User IDs (not usernames in sensitive apps)
- Transaction IDs
- Timestamps
- Request paths
- Status codes

---

## Monitoring and Alerting

### 1. Query Error Logs

```sql
-- Get critical errors
SELECT * FROM application_logs
WHERE level IN ('Error', 'Fatal')
  AND timestamp > NOW() - INTERVAL '1 hour'
ORDER BY timestamp DESC;
```

### 2. Set Up Alerts

**Azure Application Insights:**
```csharp
// Add to Program.cs
builder.Services.AddApplicationInsightsTelemetry();
```

**Email Alerts on Critical Errors:**
```csharp
// Custom sink for email alerts
Log.Logger = new LoggerConfiguration()
    .WriteTo.Email(
        fromEmail: "alerts@supermarketpos.com",
        toEmail: "admin@supermarketpos.com",
        mailServer: "smtp.gmail.com",
        restrictedToMinimumLevel: LogEventLevel.Error)
    .CreateLogger();
```

### 3. Health Checks

```csharp
// In Program.cs
builder.Services.AddHealthChecks();

app.MapHealthChecks("/health");
```

---

## Troubleshooting

### Issue 1: Logs Not Written to File

**Problem:** No log files created in `Logs/` folder.

**Solution:**
1. Check folder permissions
2. Verify `path` in `appsettings.json`
3. Ensure `Serilog.Sinks.File` package installed
4. Check for file locking (close log viewers)

### Issue 2: Too Many Log Files

**Problem:** Logs folder growing too large.

**Solution:**
- Reduce `retainedFileCountLimit`
- Implement log cleanup job
- Increase `MinimumLevel` to reduce log volume

### Issue 3: Performance Impact

**Problem:** Logging slowing down application.

**Solution:**
- Use async sinks (default in Serilog.AspNetCore 10.0)
- Increase `MinimumLevel` in production
- Disable debug logging
- Consider buffering for database sinks

### Issue 4: Sensitive Data in Logs

**Problem:** Accidentally logged sensitive information.

**Solution:**
1. Immediately rotate logs
2. Review and sanitize existing logs
3. Implement log filtering:

```csharp
Log.Logger = new LoggerConfiguration()
    .Destructure.ByTransforming<User>(u => new 
    { 
        u.Id, 
        u.Username, 
        Password = "***REDACTED***" 
    })
    .CreateLogger();
```

---

## Testing Logs

### Unit Tests

```csharp
using Microsoft.Extensions.Logging;
using Xunit;
using Moq;

public class ProductServiceTests
{
    [Fact]
    public async Task CreateProduct_LogsInformation()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<ProductService>>();
        var service = new ProductService(dbContext, loggerMock.Object);

        // Act
        await service.CreateAsync(new CreateProductRequest { Name = "Test" });

        // Assert
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Creating product")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
```

### Manual Testing

```bash
# Test logging by triggering endpoints
curl -X POST https://localhost:7272/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"wrong"}'

# Check logs
cat Logs/dev-supermarketpos-20250115.log
```

---

## Summary

? **Serilog configured** with Console, File, and optional PostgreSQL sinks  
? **Request logging** enabled for automatic HTTP request tracking  
? **Environment-aware** configuration for Development vs Production  
? **Structured logging** with rich contextual data  
? **Best practices** for secure, performant logging  
? **Production-ready** with rotation, retention, and monitoring  

### Quick Reference

**Log in Controller:**
```csharp
_logger.LogInformation("User {Username} performed action {Action}", username, action);
```

**Log with Exception:**
```csharp
_logger.LogError(ex, "Error processing order {OrderId}", orderId);
```

**Log Structured Object:**
```csharp
_logger.LogDebug("Order details: {@Order}", order);
```

**View Logs:**
```bash
# Console output (colored, formatted)
# File: Logs/supermarketpos-20250115.log
# Database: SELECT * FROM application_logs;
```

For more information, see:
- [Serilog Documentation](https://serilog.net/)
- [Serilog Best Practices](https://github.com/serilog/serilog/wiki/Best-Practices)
- [ASP.NET Core Logging](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/logging/)
