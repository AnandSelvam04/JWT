# SuperMarketPOS - Clean Architecture Guide

## ?? Table of Contents

1. [Project Overview](#project-overview)
2. [Solution Structure](#solution-structure)
3. [Clean Architecture Principles](#clean-architecture-principles)
4. [Project Layers Explained](#project-layers-explained)
5. [Dependency Rules](#dependency-rules)
6. [Folder Structure](#folder-structure)
7. [Important Components](#important-components)
8. [Design Patterns Used](#design-patterns-used)
9. [Best Practices](#best-practices)
10. [Common Pitfalls to Avoid](#common-pitfalls-to-avoid)
11. [Adding New Features](#adding-new-features)
12. [Testing Strategy](#testing-strategy)

---

## ?? Project Overview

**SuperMarketPOS** is a Point of Sale (POS) API built using **Clean Architecture** principles with **.NET 10**. The solution is designed to be maintainable, testable, and scalable by enforcing strict separation of concerns across multiple layers.

### Key Technologies
- **.NET 10** (C# 14.0)
- **ASP.NET Core Web API**
- **Entity Framework Core** with PostgreSQL
- **JWT Authentication** with refresh tokens
- **FluentValidation** for input validation
- **Serilog** for structured logging
- **Swagger/OpenAPI** for API documentation

---

## ??? Solution Structure

```
SuperMarketPOS.Api/
??? SuperMarketPOS.Api/              (Presentation Layer)
??? SuperMarketPOS.Core/             (Application Layer)
??? SuperMarketPOS.Infrastructure/   (Infrastructure Layer)
??? SuperMarketPOS.Model/            (Domain Layer)
```

### Visual Architecture Diagram

```
???????????????????????????????????????????????????????????????????
?                    PRESENTATION LAYER                           ?
?                   SuperMarketPOS.Api                            ?
?  ????????????????  ????????????????  ????????????????        ?
?  ? Controllers  ?  ? Extensions   ?  ?Authorization ?        ?
?  ?              ?  ?              ?  ?              ?        ?
?  ? AuthCtrl     ?  ? Service      ?  ? Authorize    ?        ?
?  ? AdminCtrl    ?  ? Registration ?  ? Roles        ?        ?
?  ????????????????  ????????????????  ????????????????        ?
???????????????????????????????????????????????????????????????????
                         ? depends on ?
???????????????????????????????????????????????????????????????????
?                   APPLICATION LAYER                             ?
?                   SuperMarketPOS.Core                           ?
?  ????????????????  ????????????????  ????????????????        ?
?  ? DTOs         ?  ? Validators   ?  ? Interfaces   ?        ?
?  ?              ?  ?              ?  ?              ?        ?
?  ? Request      ?  ? Fluent       ?  ? IAuthService ?        ?
?  ? Response     ?  ? Validation   ?  ? IUserMgmt    ?        ?
?  ????????????????  ????????????????  ????????????????        ?
?  ????????????????  ????????????????                           ?
?  ? Exceptions   ?  ? Constants    ?                           ?
?  ?              ?  ?              ?                           ?
?  ? Custom       ?  ? Roles        ?                           ?
?  ? Exceptions   ?  ? ErrorCodes   ?                           ?
?  ????????????????  ????????????????                           ?
???????????????????????????????????????????????????????????????????
                         ? depends on ?
???????????????????????????????????????????????????????????????????
?                  INFRASTRUCTURE LAYER                           ?
?                SuperMarketPOS.Infrastructure                    ?
?  ????????????????  ????????????????  ????????????????        ?
?  ? Services     ?  ? Persistence  ?  ? Middleware   ?        ?
?  ?              ?  ?              ?  ?              ?        ?
?  ? AuthService  ?  ? AppDbContext ?  ? Exception    ?        ?
?  ? UserMgmt     ?  ? Configs      ?  ? Handling     ?        ?
?  ????????????????  ????????????????  ????????????????        ?
???????????????????????????????????????????????????????????????????
                         ? depends on ?
???????????????????????????????????????????????????????????????????
?                      DOMAIN LAYER                               ?
?                   SuperMarketPOS.Model                          ?
?  ????????????????  ????????????????  ????????????????        ?
?  ? Entities     ?  ? Value Objects?  ? Domain Events?        ?
?  ?              ?  ?              ?  ?              ?        ?
?  ? User         ?  ? (Future)     ?  ? (Future)     ?        ?
?  ? Role         ?  ?              ?  ?              ?        ?
?  ? RefreshToken ?  ?              ?  ?              ?        ?
?  ????????????????  ????????????????  ????????????????        ?
???????????????????????????????????????????????????????????????????
```

---

## ?? Clean Architecture Principles

Clean Architecture (by Robert C. Martin) ensures:

### 1. **Dependency Rule** ??
Dependencies flow **inward only**. Outer layers depend on inner layers, never the reverse.

```
Api ? Core ? Infrastructure ? Model
 ?      ?         ?            ?
Can depend on everything to the right ?
```

### 2. **Independent of Frameworks** ??
The business logic doesn't depend on specific frameworks like ASP.NET or EF Core.

### 3. **Testable** ?
Business rules can be tested without UI, database, or external services.

### 4. **Independent of UI** ???
The UI can change without affecting business rules. Can switch from REST API to gRPC without changing Core.

### 5. **Independent of Database** ??
Can switch from PostgreSQL to SQL Server without changing business rules.

### 6. **Independent of External Services** ??
Business rules don't know about external APIs or services.

---

## ?? Project Layers Explained

### 1. SuperMarketPOS.Model (Domain Layer) ???

**Purpose**: Contains the core business entities and domain logic.

**Location**: `SuperMarketPOS.Model/`

**Contains**:
- **Entities**: Core business objects
- **Value Objects**: Immutable objects defined by their attributes
- **Domain Events**: Events that signify something happened in the domain

**Key Files**:
```
SuperMarketPOS.Model/
??? Auth/
?   ??? User.cs                  // User entity
?   ??? Role.cs                  // Role entity
?   ??? RefreshToken.cs          // Refresh token entity
??? SuperMarketPOS.Model.csproj
```

**Example Entity**:
```csharp
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

**Rules**:
- ? Plain C# classes (POCOs)
- ? No dependencies on other layers
- ? Business logic related to entities
- ? No data access code
- ? No external dependencies
- ? No UI concerns

---

### 2. SuperMarketPOS.Core (Application Layer) ??

**Purpose**: Contains application-specific business rules, DTOs, interfaces, and validation logic.

**Location**: `SuperMarketPOS.Core/`

**Contains**:
- **DTOs**: Data Transfer Objects for API requests/responses
- **Validators**: FluentValidation rules
- **Interfaces**: Service contracts
- **Exceptions**: Custom exceptions
- **Constants**: Application constants

**Key Structure**:
```
SuperMarketPOS.Core/
??? DTOs/
?   ??? Auth/
?   ?   ??? LoginRequest.cs
?   ?   ??? LoginResponse.cs
?   ?   ??? RefreshTokenRequest.cs
?   ??? User/
?       ??? CreateUserRequest.cs
?       ??? UpdateUserRequest.cs
?       ??? ChangePasswordRequest.cs
?       ??? UserResponse.cs
??? Validators/
?   ??? Auth/
?   ?   ??? LoginRequestValidator.cs      ? Moved here (Clean Architecture)
?   ??? User/
?       ??? CreateUserRequestValidator.cs
?       ??? UpdateUserRequestValidator.cs
?       ??? ChangePasswordRequestValidator.cs
??? Interfaces/
?   ??? IAuthService.cs
?   ??? IUserManagementService.cs
??? Exceptions/
?   ??? NotFoundException.cs
?   ??? UnauthorizedException.cs
?   ??? ForbiddenException.cs
?   ??? ValidationProblemException.cs
??? Constants/
?   ??? Roles.cs
??? SuperMarketPOS.Core.csproj
```

**Example DTO**:
```csharp
public class CreateUserRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
}
```

**Example Validator** (? Lives in Core, not Api):
```csharp
public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters");
    }
}
```

**Example Interface**:
```csharp
public interface IUserManagementService
{
    Task<UserResponse> CreateUserAsync(CreateUserRequest request);
    Task<UserResponse> GetUserByIdAsync(int userId);
    Task<IEnumerable<UserResponse>> GetAllUsersAsync();
    Task<bool> DeleteUserAsync(int userId);
}
```

**Rules**:
- ? DTOs for data transfer
- ? Validators for business rules
- ? Interfaces for services
- ? Custom exceptions
- ? Can depend on Model layer
- ? No implementation details
- ? No database code
- ? No HTTP concerns
- ? No framework dependencies

---

### 3. SuperMarketPOS.Infrastructure (Infrastructure Layer) ??

**Purpose**: Contains implementation of interfaces defined in Core, database access, and external services.

**Location**: `SuperMarketPOS.Infrastructure/`

**Contains**:
- **Services**: Implementation of Core interfaces
- **Persistence**: DbContext, configurations, migrations
- **Middleware**: Custom middleware components
- **External Services**: Third-party integrations (future)

**Key Structure**:
```
SuperMarketPOS.Infrastructure/
??? Services/
?   ??? AuthService.cs                    // Implements IAuthService
?   ??? UserManagementService.cs          // Implements IUserManagementService
??? Persistence/
?   ??? AppDbContext.cs                   // EF Core DbContext
?   ??? Configurations/
?   ?   ??? UserConfiguration.cs
?   ?   ??? RoleConfiguration.cs
?   ?   ??? RefreshTokenConfiguration.cs
?   ??? Migrations/
?       ??? (auto-generated migrations)
??? Middleware/
?   ??? ExceptionHandlingMiddleware.cs
?   ??? ExceptionHandlingMiddlewareExtensions.cs
??? SuperMarketPOS.Infrastructure.csproj
```

**Example Service Implementation**:
```csharp
public class UserManagementService : IUserManagementService
{
    private readonly AppDbContext _db;
    private readonly ILogger<UserManagementService> _logger;
    private readonly PasswordHasher<User> _hasher = new();

    public UserManagementService(AppDbContext db, ILogger<UserManagementService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<UserResponse> CreateUserAsync(CreateUserRequest request)
    {
        // Implementation details
        // - Database access
        // - Password hashing
        // - Validation
        // - Exception handling
    }
}
```

**Example DbContext**:
```csharp
public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
    }
}
```

**Rules**:
- ? Implements Core interfaces
- ? Database access (EF Core)
- ? External service calls
- ? Can depend on Core and Model
- ? No business logic (delegates to Core)
- ? No UI concerns

---

### 4. SuperMarketPOS.Api (Presentation Layer) ??

**Purpose**: Handles HTTP requests, coordinates application flow, and returns responses.

**Location**: `SuperMarketPOS.Api/`

**Contains**:
- **Controllers**: API endpoints
- **Extensions**: Dependency injection, middleware registration
- **Authorization**: Custom authorization attributes
- **Configuration**: appsettings.json, Program.cs

**Key Structure**:
```
SuperMarketPOS.Api/
??? Controllers/
?   ??? AuthController.cs                 // Authentication endpoints
?   ??? AdminController.cs                // Admin user management
??? Extensions/
?   ??? ServiceRegisterExtension.cs       // Service registration
?   ??? ServiceCollectionExtension.cs     // Database, JWT, CORS
?   ??? ApplicationBuilderExtensions.cs   // Middleware pipeline
??? Authorization/
?   ??? AuthorizeRolesAttribute.cs        // Role-based authorization
??? ReadMe/
?   ??? JWT-Authentication-Service.md
?   ??? Exception-Handling.md
?   ??? Serilog-Logging.md
?   ??? User-Management.md
?   ??? Admin-Creation-Process.md
??? Program.cs                            // Application entry point
??? appsettings.json                      // Configuration
??? appsettings.Development.json          // Dev configuration
??? SuperMarketPOS.Api.csproj
```

**Example Controller**:
```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
[AuthorizeRoles(Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IUserManagementService userManagementService, 
        ILogger<AdminController> logger)
    {
        _userManagementService = userManagementService;
        _logger = logger;
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManagementService.CreateUserAsync(request);
        return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
    }
}
```

**Example Service Registration**:
```csharp
public static class ServiceRegisterExtension
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        // Auth services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();

        // User management services
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();

        return services;
    }
}
```

**Rules**:
- ? Controllers coordinate flow
- ? Dependency injection
- ? HTTP concerns (status codes, headers)
- ? Can depend on Core and Infrastructure
- ? No business logic
- ? No data access code
- ? No validation logic (use validators from Core)

---

## ?? Dependency Rules

### Allowed Dependencies (?)

```
SuperMarketPOS.Api
??? ? SuperMarketPOS.Core
??? ? SuperMarketPOS.Infrastructure
??? ? SuperMarketPOS.Model (transitive via Core)

SuperMarketPOS.Core
??? ? SuperMarketPOS.Model

SuperMarketPOS.Infrastructure
??? ? SuperMarketPOS.Core
??? ? SuperMarketPOS.Model (transitive via Core)

SuperMarketPOS.Model
??? ? No dependencies
```

### Forbidden Dependencies (?)

```
SuperMarketPOS.Model
??? ? Cannot reference SuperMarketPOS.Core
??? ? Cannot reference SuperMarketPOS.Infrastructure
??? ? Cannot reference SuperMarketPOS.Api

SuperMarketPOS.Core
??? ? Cannot reference SuperMarketPOS.Infrastructure
??? ? Cannot reference SuperMarketPOS.Api

SuperMarketPOS.Infrastructure
??? ? Cannot reference SuperMarketPOS.Api
```

### Dependency Flow Visualization

```
???????????????????
? Model (Domain)  ?  ? No dependencies
???????????????????
         ?
         ? depends on
???????????????????
?  Core (App)     ?  ? Depends on: Model
???????????????????
         ?
         ? depends on
???????????????????
? Infrastructure  ?  ? Depends on: Core, Model
???????????????????
         ?
         ? depends on
???????????????????
?  Api (Present)  ?  ? Depends on: All layers
???????????????????
```

---

## ?? Folder Structure

### Complete Project Structure

```
SuperMarketPOS.Api/
?
??? SuperMarketPOS.Api/                     (Presentation)
?   ??? Controllers/
?   ?   ??? AuthController.cs
?   ?   ??? AdminController.cs
?   ??? Extensions/
?   ?   ??? ServiceRegisterExtension.cs
?   ?   ??? ServiceCollectionExtension.cs
?   ?   ??? ApplicationBuilderExtensions.cs
?   ??? Authorization/
?   ?   ??? AuthorizeRolesAttribute.cs
?   ??? ReadMe/
?   ?   ??? JWT-Authentication-Service.md
?   ?   ??? Exception-Handling.md
?   ?   ??? Serilog-Logging.md
?   ?   ??? User-Management.md
?   ?   ??? Admin-Creation-Process.md
?   ?   ??? Clean-Architecture-Guide.md     (This file)
?   ??? Logs/
?   ?   ??? (Serilog log files)
?   ??? Program.cs
?   ??? appsettings.json
?   ??? appsettings.Development.json
?   ??? SuperMarketPOS.Api.csproj
?
??? SuperMarketPOS.Core/                    (Application)
?   ??? DTOs/
?   ?   ??? Auth/
?   ?   ?   ??? LoginRequest.cs
?   ?   ?   ??? LoginResponse.cs
?   ?   ?   ??? RefreshTokenRequest.cs
?   ?   ??? User/
?   ?       ??? CreateUserRequest.cs
?   ?       ??? UpdateUserRequest.cs
?   ?       ??? ChangePasswordRequest.cs
?   ?       ??? UserResponse.cs
?   ??? Validators/                         ? All validators here
?   ?   ??? Auth/
?   ?   ?   ??? LoginRequestValidator.cs
?   ?   ??? User/
?   ?       ??? CreateUserRequestValidator.cs
?   ?       ??? UpdateUserRequestValidator.cs
?   ?       ??? ChangePasswordRequestValidator.cs
?   ??? Interfaces/
?   ?   ??? IAuthService.cs
?   ?   ??? IUserManagementService.cs
?   ??? Exceptions/
?   ?   ??? NotFoundException.cs
?   ?   ??? UnauthorizedException.cs
?   ?   ??? ForbiddenException.cs
?   ?   ??? ValidationProblemException.cs
?   ??? Constants/
?   ?   ??? Roles.cs
?   ??? SuperMarketPOS.Core.csproj
?
??? SuperMarketPOS.Infrastructure/          (Infrastructure)
?   ??? Services/
?   ?   ??? AuthService.cs
?   ?   ??? UserManagementService.cs
?   ??? Persistence/
?   ?   ??? AppDbContext.cs
?   ?   ??? Configurations/
?   ?   ?   ??? UserConfiguration.cs
?   ?   ?   ??? RoleConfiguration.cs
?   ?   ?   ??? RefreshTokenConfiguration.cs
?   ?   ??? Migrations/
?   ?       ??? (EF Core migrations)
?   ??? Middleware/
?   ?   ??? ExceptionHandlingMiddleware.cs
?   ?   ??? ExceptionHandlingMiddlewareExtensions.cs
?   ??? SuperMarketPOS.Infrastructure.csproj
?
??? SuperMarketPOS.Model/                   (Domain)
?   ??? Auth/
?   ?   ??? User.cs
?   ?   ??? Role.cs
?   ?   ??? RefreshToken.cs
?   ??? SuperMarketPOS.Model.csproj
?
??? SuperMarketPOS.sln                      (Solution file)
```

---

## ?? Important Components

### 1. DTOs (Data Transfer Objects)

**Location**: `SuperMarketPOS.Core/DTOs/`

**Purpose**: 
- Transfer data between layers
- Shape API requests and responses
- Protect domain entities from external exposure

**Rules**:
- ? Simple POCOs with properties
- ? No business logic
- ? Validation via FluentValidation (in Validators folder)
- ? Don't map 1:1 with entities

**Example**:
```csharp
// Request DTO
public class CreateUserRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
}

// Response DTO
public class UserResponse
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

---

### 2. Validators

**Location**: `SuperMarketPOS.Core/Validators/` ?

**Purpose**: 
- Enforce business rules
- Validate input data
- Provide clear error messages

**Important**: Validators MUST be in Core, not Api!

**Example**:
```csharp
public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters")
            .MaximumLength(50).WithMessage("Username must not exceed 50 characters")
            .Matches("^[a-zA-Z0-9._@-]+$")
                .WithMessage("Username can only contain letters, numbers, and ._@- characters");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");

        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage("Role ID must be greater than 0");
    }
}
```

---

### 3. Interfaces

**Location**: `SuperMarketPOS.Core/Interfaces/`

**Purpose**: 
- Define service contracts
- Enable dependency inversion
- Facilitate testing (mocking)

**Example**:
```csharp
public interface IUserManagementService
{
    Task<UserResponse> CreateUserAsync(CreateUserRequest request);
    Task<UserResponse> GetUserByIdAsync(int userId);
    Task<IEnumerable<UserResponse>> GetAllUsersAsync();
    Task<UserResponse> UpdateUserAsync(UpdateUserRequest request);
    Task<bool> ChangePasswordAsync(ChangePasswordRequest request);
    Task<bool> ActivateUserAsync(int userId);
    Task<bool> DeactivateUserAsync(int userId);
    Task<bool> DeleteUserAsync(int userId);
}
```

---

### 4. Custom Exceptions

**Location**: `SuperMarketPOS.Core/Exceptions/`

**Purpose**: 
- Represent specific error conditions
- Provide meaningful error context
- Enable consistent error handling

**Examples**:
```csharp
// 404 Not Found
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// 401 Unauthorized
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}

// 403 Forbidden
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

// 400 Bad Request (Validation)
public class ValidationProblemException : Exception
{
    public string PropertyName { get; }
    public ValidationProblemException(string propertyName, string message) 
        : base(message)
    {
        PropertyName = propertyName;
    }
}
```

---

### 5. Middleware

**Location**: `SuperMarketPOS.Infrastructure/Middleware/`

**Purpose**: 
- Handle cross-cutting concerns
- Global exception handling
- Request/response logging

**Example**:
```csharp
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next, 
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Map exception to HTTP status code
        // Return RFC 7807 ProblemDetails
    }
}
```

---

### 6. Entity Configurations

**Location**: `SuperMarketPOS.Infrastructure/Persistence/Configurations/`

**Purpose**: 
- Configure EF Core mappings
- Define database schema
- Seed initial data

**Example**:
```csharp
public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        
        builder.HasKey(r => r.Id);
        
        builder.Property(r => r.Id)
            .HasColumnName("role_id");
            
        builder.Property(r => r.RoleName)
            .HasColumnName("role_name")
            .HasMaxLength(50)
            .IsRequired();

        // Seed data
        builder.HasData(
            new Role { Id = 1, RoleName = "Admin" },
            new Role { Id = 2, RoleName = "Cashier" }
        );
    }
}
```

---

## ?? Design Patterns Used

### 1. Repository Pattern
**Location**: `SuperMarketPOS.Infrastructure/Persistence/`

```csharp
// DbContext acts as a repository
public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
}
```

### 2. Dependency Injection
**Location**: `SuperMarketPOS.Api/Extensions/ServiceRegisterExtension.cs`

```csharp
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IUserManagementService, UserManagementService>();
```

### 3. Factory Pattern (JWT Token Generation)
**Location**: `SuperMarketPOS.Infrastructure/Services/AuthService.cs`

```csharp
private string GenerateJwtToken(User user, out DateTime expiresAt)
{
    // Token creation logic
}
```

### 4. Strategy Pattern (Validation)
**Location**: `SuperMarketPOS.Core/Validators/`

Different validators for different DTOs:
```csharp
IValidator<LoginRequest>
IValidator<CreateUserRequest>
IValidator<UpdateUserRequest>
```

### 5. Middleware Pattern
**Location**: `SuperMarketPOS.Infrastructure/Middleware/`

```csharp
app.UseGlobalExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCorsPolicy();
```

### 6. Builder Pattern (Fluent API)
**Location**: Entity configurations

```csharp
builder.ToTable("users")
    .HasKey(u => u.Id)
    .Property(u => u.Username)
    .IsRequired();
```

---

## ? Best Practices

### 1. Naming Conventions

#### DTOs
```csharp
// Requests end with "Request"
CreateUserRequest
UpdateUserRequest
LoginRequest

// Responses end with "Response"
UserResponse
LoginResponse
```

#### Validators
```csharp
// Validators end with "Validator"
CreateUserRequestValidator
LoginRequestValidator
```

#### Interfaces
```csharp
// Start with "I"
IAuthService
IUserManagementService
```

#### Exceptions
```csharp
// End with "Exception"
NotFoundException
UnauthorizedException
ValidationProblemException
```

### 2. Async/Await Pattern
Always use async for database operations:

```csharp
// ? Correct
public async Task<UserResponse> GetUserByIdAsync(int userId)
{
    var user = await _db.Users.FindAsync(userId);
    return MapToResponse(user);
}

// ? Wrong
public UserResponse GetUserById(int userId)
{
    var user = _db.Users.Find(userId);
    return MapToResponse(user);
}
```

### 3. Dependency Injection
Always inject dependencies via constructor:

```csharp
// ? Correct
public class AdminController : ControllerBase
{
    private readonly IUserManagementService _service;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IUserManagementService service,
        ILogger<AdminController> logger)
    {
        _service = service;
        _logger = logger;
    }
}

// ? Wrong - Don't create instances
public class AdminController : ControllerBase
{
    private readonly UserManagementService _service = new UserManagementService();
}
```

### 4. Logging
Use structured logging with Serilog:

```csharp
// ? Correct - Structured logging
_logger.LogInformation("Creating user with username: {Username}", request.Username);

// ? Wrong - String concatenation
_logger.LogInformation("Creating user with username: " + request.Username);
```

### 5. Exception Handling
Use custom exceptions for domain errors:

```csharp
// ? Correct
if (user == null)
    throw new NotFoundException($"User with ID '{userId}' was not found");

// ? Wrong
if (user == null)
    throw new Exception("User not found");
```

### 6. Validation
Use FluentValidation for input validation:

```csharp
// ? Correct - In Core project
public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty();
    }
}

// ? Wrong - Manual validation in controller
if (string.IsNullOrEmpty(request.Username))
    return BadRequest("Username is required");
```

### 7. Service Layer
Keep business logic in services, not controllers:

```csharp
// ? Correct - Controller delegates to service
[HttpPost("users")]
public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
{
    var user = await _userManagementService.CreateUserAsync(request);
    return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
}

// ? Wrong - Business logic in controller
[HttpPost("users")]
public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
{
    var user = new User { Username = request.Username };
    var hasher = new PasswordHasher<User>();
    user.PasswordHash = hasher.HashPassword(user, request.Password);
    _db.Users.Add(user);
    await _db.SaveChangesAsync();
    return Ok(user);
}
```

---

## ?? Common Pitfalls to Avoid

### 1. ? Validators in Api Project
```
? SuperMarketPOS.Api/Validators/Auth/LoginRequestValidator.cs
? SuperMarketPOS.Core/Validators/Auth/LoginRequestValidator.cs
```

**Why**: Validators contain business rules and belong in the Core layer.

### 2. ? Business Logic in Controllers
```csharp
// ? Wrong
[HttpPost("users")]
public async Task<IActionResult> CreateUser(CreateUserRequest request)
{
    // Password hashing in controller
    var hasher = new PasswordHasher<User>();
    var hash = hasher.HashPassword(null, request.Password);
    
    // Database access in controller
    _db.Users.Add(new User { PasswordHash = hash });
    await _db.SaveChangesAsync();
    
    return Ok();
}

// ? Correct
[HttpPost("users")]
public async Task<IActionResult> CreateUser(CreateUserRequest request)
{
    var user = await _userManagementService.CreateUserAsync(request);
    return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
}
```

### 3. ? Direct Entity Exposure
```csharp
// ? Wrong - Returning entity directly
[HttpGet("users/{id}")]
public async Task<IActionResult> GetUser(int id)
{
    var user = await _db.Users.FindAsync(id);
    return Ok(user);  // Exposes password hash!
}

// ? Correct - Return DTO
[HttpGet("users/{id}")]
public async Task<IActionResult> GetUser(int id)
{
    var user = await _userManagementService.GetUserByIdAsync(id);
    return Ok(user);  // Returns UserResponse (no password hash)
}
```

### 4. ? Circular Dependencies
```csharp
// ? Wrong
SuperMarketPOS.Model references SuperMarketPOS.Core  // NEVER!
SuperMarketPOS.Core references SuperMarketPOS.Infrastructure  // NEVER!

// ? Correct
SuperMarketPOS.Api ? Core ? Infrastructure ? Model
```

### 5. ? Service Locator Anti-Pattern
```csharp
// ? Wrong - Service Locator
public class MyController : ControllerBase
{
    public MyController(IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetService<IUserManagementService>();
    }
}

// ? Correct - Constructor Injection
public class MyController : ControllerBase
{
    private readonly IUserManagementService _service;
    
    public MyController(IUserManagementService service)
    {
        _service = service;
    }
}
```

### 6. ? Tight Coupling to Infrastructure
```csharp
// ? Wrong - Core depends on EF Core
public class UserService
{
    public async Task<User> GetUserAsync(int id)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
    }
}

// ? Correct - Core uses interface
public interface IUserRepository
{
    Task<User> GetByIdAsync(int id);
}

// Implementation in Infrastructure
public class UserRepository : IUserRepository
{
    public async Task<User> GetByIdAsync(int id)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
    }
}
```

---

## ?? Adding New Features

### Step-by-Step Guide

Let's add a new feature: **Product Management**

#### Step 1: Create Domain Entity (Model Layer)
**File**: `SuperMarketPOS.Model/Products/Product.cs`

```csharp
namespace SuperMarketPOS.Model.Products
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
```

#### Step 2: Create DTOs (Core Layer)
**File**: `SuperMarketPOS.Core/DTOs/Product/CreateProductRequest.cs`

```csharp
namespace SuperMarketPOS.Core.DTOs.Product
{
    public class CreateProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
```

**File**: `SuperMarketPOS.Core/DTOs/Product/ProductResponse.cs`

```csharp
namespace SuperMarketPOS.Core.DTOs.Product
{
    public class ProductResponse
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
```

#### Step 3: Create Validator (Core Layer)
**File**: `SuperMarketPOS.Core/Validators/Product/CreateProductRequestValidator.cs`

```csharp
using FluentValidation;
using SuperMarketPOS.Core.DTOs.Product;

namespace SuperMarketPOS.Core.Validators.Product
{
    public class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
    {
        public CreateProductRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Product name is required")
                .MaximumLength(100).WithMessage("Name must not exceed 100 characters");

            RuleFor(x => x.Barcode)
                .NotEmpty().WithMessage("Barcode is required")
                .MaximumLength(50).WithMessage("Barcode must not exceed 50 characters");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Price must be greater than 0");

            RuleFor(x => x.Stock)
                .GreaterThanOrEqualTo(0).WithMessage("Stock cannot be negative");
        }
    }
}
```

#### Step 4: Create Interface (Core Layer)
**File**: `SuperMarketPOS.Core/Interfaces/IProductService.cs`

```csharp
using SuperMarketPOS.Core.DTOs.Product;

namespace SuperMarketPOS.Core.Interfaces
{
    public interface IProductService
    {
        Task<ProductResponse> CreateProductAsync(CreateProductRequest request);
        Task<ProductResponse> GetProductByIdAsync(int productId);
        Task<IEnumerable<ProductResponse>> GetAllProductsAsync();
        Task<ProductResponse> UpdateProductAsync(int productId, UpdateProductRequest request);
        Task<bool> DeleteProductAsync(int productId);
    }
}
```

#### Step 5: Implement Service (Infrastructure Layer)
**File**: `SuperMarketPOS.Infrastructure/Services/ProductService.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using SuperMarketPOS.Core.DTOs.Product;
using SuperMarketPOS.Core.Exceptions;
using SuperMarketPOS.Core.Interfaces;
using SuperMarketPOS.Infrastructure.Persistence;
using SuperMarketPOS.Model.Products;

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

        public async Task<ProductResponse> CreateProductAsync(CreateProductRequest request)
        {
            _logger.LogInformation("Creating product: {Name}", request.Name);

            // Check barcode uniqueness
            var exists = await _db.Products.AnyAsync(p => p.Barcode == request.Barcode);
            if (exists)
            {
                throw new ValidationProblemException("Barcode", "Barcode already exists");
            }

            var product = new Product
            {
                Name = request.Name,
                Barcode = request.Barcode,
                Price = request.Price,
                Stock = request.Stock,
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Product created: {ProductId}", product.Id);

            return MapToResponse(product);
        }

        private ProductResponse MapToResponse(Product product)
        {
            return new ProductResponse
            {
                ProductId = product.Id,
                Name = product.Name,
                Barcode = product.Barcode,
                Price = product.Price,
                Stock = product.Stock,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt
            };
        }
    }
}
```

#### Step 6: Create EF Configuration (Infrastructure Layer)
**File**: `SuperMarketPOS.Infrastructure/Persistence/Configurations/ProductConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperMarketPOS.Model.Products;

namespace SuperMarketPOS.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("products");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Id)
                .HasColumnName("product_id");

            builder.Property(p => p.Name)
                .HasColumnName("name")
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(p => p.Barcode)
                .HasColumnName("barcode")
                .HasMaxLength(50)
                .IsRequired();

            builder.HasIndex(p => p.Barcode)
                .IsUnique();

            builder.Property(p => p.Price)
                .HasColumnName("price")
                .HasPrecision(10, 2);

            builder.Property(p => p.Stock)
                .HasColumnName("stock");

            builder.Property(p => p.IsActive)
                .HasColumnName("is_active");

            builder.Property(p => p.CreatedAt)
                .HasColumnName("created_at");
        }
    }
}
```

#### Step 7: Update DbContext (Infrastructure Layer)
**File**: `SuperMarketPOS.Infrastructure/Persistence/AppDbContext.cs`

```csharp
public DbSet<Product> Products { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfiguration(new UserConfiguration());
    modelBuilder.ApplyConfiguration(new RoleConfiguration());
    modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
    modelBuilder.ApplyConfiguration(new ProductConfiguration());  // Add this
}
```

#### Step 8: Create Controller (Api Layer)
**File**: `SuperMarketPOS.Api/Controllers/ProductController.cs`

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperMarketPOS.Api.Authorization;
using SuperMarketPOS.Core.Constants;
using SuperMarketPOS.Core.DTOs.Product;
using SuperMarketPOS.Core.Interfaces;

namespace SuperMarketPOS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly ILogger<ProductController> _logger;

        public ProductController(
            IProductService productService,
            ILogger<ProductController> logger)
        {
            _productService = productService;
            _logger = logger;
        }

        [HttpPost]
        [AuthorizeRoles(Roles.Admin)]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var product = await _productService.CreateProductAsync(request);
            return CreatedAtAction(nameof(GetProduct), new { id = product.ProductId }, product);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            return Ok(product);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _productService.GetAllProductsAsync();
            return Ok(products);
        }
    }
}
```

#### Step 9: Register Services (Api Layer)
**File**: `SuperMarketPOS.Api/Extensions/ServiceRegisterExtension.cs`

```csharp
// Product services
services.AddScoped<IProductService, ProductService>();
services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
```

#### Step 10: Create Migration
```bash
dotnet ef migrations add AddProducts --project SuperMarketPOS.Infrastructure --startup-project SuperMarketPOS.Api
dotnet ef database update --project SuperMarketPOS.Infrastructure --startup-project SuperMarketPOS.Api
```

---

## ?? Testing Strategy

### Unit Tests (Service Layer)

**File**: `SuperMarketPOS.Tests/Services/ProductServiceTests.cs`

```csharp
using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using SuperMarketPOS.Infrastructure.Services;

public class ProductServiceTests
{
    [Fact]
    public async Task CreateProductAsync_ValidRequest_CreatesProduct()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb")
            .Options;

        using var context = new AppDbContext(options);
        var logger = Mock.Of<ILogger<ProductService>>();
        var service = new ProductService(context, logger);

        var request = new CreateProductRequest
        {
            Name = "Test Product",
            Barcode = "123456",
            Price = 9.99m,
            Stock = 100
        };

        // Act
        var result = await service.CreateProductAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Product", result.Name);
        Assert.Equal("123456", result.Barcode);
    }
}
```

### Integration Tests (Controller + Service)

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;

public class ProductControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProductControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateProduct_AsAdmin_ReturnsCreated()
    {
        // Arrange
        var adminToken = await GetAdminToken();
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", adminToken);

        var request = new CreateProductRequest
        {
            Name = "Test Product",
            Barcode = "123456",
            Price = 9.99m,
            Stock = 100
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/product", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
```

---

## ?? Related Documentation

- **[User Management](./User-Management.md)** - User CRUD operations and role management
- **[Admin Creation Process](./Admin-Creation-Process.md)** - Admin user creation workflow
- **[JWT Authentication](./JWT-Authentication-Service.md)** - JWT token generation and validation
- **[Exception Handling](./Exception-Handling.md)** - Global error handling middleware
- **[Serilog Logging](./Serilog-Logging.md)** - Structured logging configuration

---

## ?? Summary

### Clean Architecture Benefits

? **Separation of Concerns**: Each layer has a specific responsibility  
? **Testability**: Business logic can be tested independently  
? **Maintainability**: Easy to modify and extend  
? **Flexibility**: Easy to swap implementations (e.g., database)  
? **Independence**: Frameworks and tools are details, not core  

### Key Takeaways

1. **Dependencies flow inward**: Api ? Core ? Infrastructure ? Model
2. **Validators belong in Core**: Business rules stay in the application layer
3. **DTOs protect entities**: Never expose domain entities directly
4. **Interfaces enable flexibility**: Program to interfaces, not implementations
5. **Services contain logic**: Keep controllers thin, services thick
6. **Custom exceptions for clarity**: Use domain-specific exceptions
7. **Async all the way**: Use async/await for I/O operations
8. **Dependency injection**: Constructor injection for all dependencies

### Quick Checklist for New Features

- [ ] Create entity in **Model** layer
- [ ] Create DTOs in **Core/DTOs**
- [ ] Create validator in **Core/Validators** ? (Not Api!)
- [ ] Create interface in **Core/Interfaces**
- [ ] Implement service in **Infrastructure/Services**
- [ ] Create EF configuration in **Infrastructure/Persistence/Configurations**
- [ ] Update DbContext with new DbSet
- [ ] Create controller in **Api/Controllers**
- [ ] Register services in **ServiceRegisterExtension**
- [ ] Create and run migrations
- [ ] Write unit tests
- [ ] Write integration tests
- [ ] Update documentation

---

**Last Updated**: January 2024  
**Version**: 1.0  
**Target Framework**: .NET 10  
**Architecture**: Clean Architecture (Onion Architecture)

---

**Maintained by**: SuperMarketPOS Development Team  
**Questions?** Refer to individual component documentation in the `ReadMe/` folder.
