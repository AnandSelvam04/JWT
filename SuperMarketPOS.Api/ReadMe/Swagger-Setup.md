# Swagger & JWT Setup Guide for SuperMarketPOS API

This document explains how Swagger (OpenAPI) is configured in the SuperMarketPOS API project and how to use it with JWT authentication.

## 1. Packages

The following NuGet packages are used:

- `Swashbuckle.AspNetCore` (10.1.0)
- `Microsoft.OpenApi` (2.3.0)
- `Microsoft.AspNetCore.OpenApi` (10.0.1)

These are already referenced in `SuperMarketPOS.Api.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="FluentValidation" Version="12.1.1" />
  <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.1" />
  <PackageReference Include="Microsoft.OpenApi" Version="2.3.0" />
  <PackageReference Include="Swashbuckle.AspNetCore" Version="10.1.0" />
</ItemGroup>
```

## 2. Service Registration (Swagger)

Swagger configuration for the generator lives in `SuperMarketPOS.Api/Extensions/SwaggerServiceExtension.cs`.

```csharp
namespace SuperMarketPOS.Api.Extensions
{
    public static class SwaggerServiceExtension
    {
        public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo 
                { 
                    Title = "SuperMarketPOS API", 
                    Version = "v1",
                    Description = "SuperMarket POS API with JWT Authentication",
                    Contact = new Microsoft.OpenApi.OpenApiContact
                    {
                        Name = "SuperMarketPOS Team",
                        Email = "support@supermarketpos.com"
                    }
                });

                // Define the Bearer security scheme
                options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
                    In = Microsoft.OpenApi.ParameterLocation.Header,
                    Type = Microsoft.OpenApi.SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });

                // Apply Bearer scheme globally
                options.AddSecurityRequirement(_ => new Microsoft.OpenApi.OpenApiSecurityRequirement
                {
                    {
                        new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer"),
                        new List<string>()
                    }
                });
            });

            return services;
        }
    }
}
```

### Key Points

- `AddEndpointsApiExplorer()` enables endpoint discovery.
- `AddSwaggerGen(...)` registers Swashbuckle generator.
- `AddSecurityDefinition("Bearer", ...)` defines JWT Bearer scheme.
- `AddSecurityRequirement(...)` makes JWT available for all operations.

## 3. Application Builder Extension (`UseSuperMarketPOSSwagger`)

The middleware setup for Swagger UI is encapsulated in `SuperMarketPOS.Api/Extensions/ApplicationBuilderExtensions.cs`.

```csharp
namespace SuperMarketPOS.Api.Extensions
{
    public static class ApplicationBuilderExtensions
    {
        public static WebApplication UseSuperMarketPOSSwagger(this WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SuperMarketPOS API v1");
                    c.RoutePrefix = string.Empty; // Swagger UI at root (https://localhost:7001/)
                    c.DocumentTitle = "SuperMarketPOS API Documentation";
                    c.DefaultModelsExpandDepth(-1); // Collapse models by default
                });
            }
            return app;
        }
    }
}
```

This keeps `Program.cs` clean and centralizes Swagger UI configuration.

## 4. Wiring Swagger in `Program.cs`

File: `SuperMarketPOS.Api/Program.cs`

```csharp
using SuperMarketPOS.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Service Registration
builder.Services
    .AddPersistence(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration)
    .AddSwaggerWithJwt()
    .AddApplicationServices();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseSuperMarketPOSSwagger();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
```

## 5. Running Swagger

1. From the solution root:

   ```bash
   dotnet run --project SuperMarketPOS.Api/SuperMarketPOS.Api.csproj
   ```

2. Open browser:

   - Swagger UI (dev): `https://localhost:7001/`
   - Swagger JSON: `https://localhost:7001/swagger/v1/swagger.json`

3. You should see the Swagger UI with all your controllers (`AuthController`, etc.).

## 6. Using JWT in Swagger UI

1. First, call `POST /api/auth/login` with a valid username/password.
2. Copy the `accessToken` from the response.
3. In the Swagger UI:
   - Click **Authorize** (lock icon on top-right).
   - In the value box, type:

     ```
     Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
     ```

   - Click **Authorize** and then **Close**.
4. Now all protected endpoints (`[Authorize]`) will send the `Authorization: Bearer ...` header automatically.

## 7. Securing Swagger in Production

Recommended options for production:

- Only expose Swagger in development (already handled by `UseSuperMarketPOSSwagger`).
- Additionally, you can:
  - Protect Swagger behind a reverse proxy with IP filtering.
  - Require authentication for Swagger UI by wrapping the `/swagger` path.

## 8. Customizing Swagger Further

Common customizations inside `AddSwaggerWithJwt`:

### 8.1 Include XML Comments

1. Enable XML comments in `SuperMarketPOS.Api.csproj`:

   ```xml
   <PropertyGroup>
     <GenerateDocumentationFile>true</GenerateDocumentationFile>
     <NoWarn>$(NoWarn);1591</NoWarn>
   </PropertyGroup>
   ```

2. Then in `AddSwaggerWithJwt`:

   ```csharp
   var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
   var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
   if (File.Exists(xmlPath))
   {
       options.IncludeXmlComments(xmlPath);
   }
   ```

### 8.2 Grouping Endpoints by Version or Area

```csharp
options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo { Title = "SuperMarketPOS API v1", Version = "v1" });
// Later you could add v2
// options.SwaggerDoc("v2", new OpenApiInfo { Title = "SuperMarketPOS API v2", Version = "v2" });
```

### 8.3 Operation Filters / Schema Filters

You can add filters if needed:

```csharp
// options.OperationFilter<YourCustomOperationFilter>();
// options.SchemaFilter<YourCustomSchemaFilter>();
```

## 9. Quick Checklist

- [x] `Swashbuckle.AspNetCore` and `Microsoft.OpenApi` installed
- [x] `AddSwaggerWithJwt` extension implemented
- [x] `UseSuperMarketPOSSwagger` used in `Program.cs`
- [x] `AuthController` exposes `/api/auth/login` for token generation
- [x] Swagger UI available at `https://localhost:7001/`
- [x] Authorize button works with `Bearer {token}`

This file lives at:

`SuperMarketPOS.Api/ReadMe/Swagger-Setup.md`

You can open it directly in Visual Studio or in Explorer under:

`C:\Users\psana\source\repos\SuperMarketPOS.Api\SuperMarketPOS.Api\ReadMe\Swagger-Setup.md`
