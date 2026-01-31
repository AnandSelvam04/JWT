# Global Exception Handling

This document describes the global exception handling middleware implementation in the SuperMarketPOS API following Clean Architecture principles.

## Architecture Overview

The exception handling implementation follows Clean Architecture with clear separation of concerns:

```
SuperMarketPOS.Core (Domain Layer)
??? Exceptions/
    ??? ValidationProblemException.cs    - 400 Bad Request (validation errors)
    ??? UnauthorizedException.cs         - 401 Unauthorized
    ??? ForbiddenException.cs            - 403 Forbidden
    ??? NotFoundException.cs             - 404 Not Found

SuperMarketPOS.Infrastructure (Infrastructure Layer)
??? Middleware/
    ??? ExceptionHandlingMiddleware.cs           - Global exception handler
    ??? ExceptionHandlingMiddlewareExtensions.cs - UseGlobalExceptionHandler() extension

SuperMarketPOS.Api (Presentation Layer)
??? Extensions/
    ??? ApplicationBuilderExtensions.cs  - Swagger and CORS extensions
```

## Custom Exceptions

### 1. ValidationProblemException
Used for model validation errors (400 Bad Request).

**Usage Example:**
```csharp
var errors = new Dictionary<string, string[]>
{
    ["Username"] = new[] { "Username is required" },
    ["Password"] = new[] { "Password must be at least 8 characters" }
};
throw new ValidationProblemException(errors);
```

**Response:**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "urn:trace:0HN7AGHD2FGQ0",
  "errors": {
    "username": ["Username is required"],
    "password": ["Password must be at least 8 characters"]
  },
  "path": "/api/auth/login"
}
```

### 2. UnauthorizedException
Used for authentication failures (401 Unauthorized).

**Usage Example:**
```csharp
throw new UnauthorizedException("Invalid username or password");
```

**Response:**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Invalid username or password",
  "instance": "urn:trace:0HN7AGHD2FGQ0",
  "path": "/api/auth/login"
}
```

### 3. ForbiddenException
Used when user lacks permissions (403 Forbidden).

**Usage Example:**
```csharp
throw new ForbiddenException("You do not have permission to access this resource");
```

**Response:**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.3",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have permission to access this resource",
  "instance": "urn:trace:0HN7AGHD2FGQ0",
  "path": "/api/products/123"
}
```

### 4. NotFoundException
Used when a requested resource doesn't exist (404 Not Found).

**Usage Example:**
```csharp
// Simple usage
throw new NotFoundException("User not found");

// With entity name and key
throw new NotFoundException("Product", productId);
// Output: Entity "Product" (123) was not found.
```

**Response:**
```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
  "title": "Resource not found",
  "status": 404,
  "detail": "Entity \"Product\" (123) was not found.",
  "instance": "urn:trace:0HN7AGHD2FGQ0",
  "path": "/api/products/123"
}
```

## Exception Handling Middleware

### Features

1. **Automatic Exception Handling**: Catches all unhandled exceptions globally
2. **Structured Error Responses**: Returns RFC 7807 ProblemDetails format
3. **Detailed Logging**: Logs all exceptions with trace IDs
4. **Environment-Aware**: Shows stack traces only in Development mode
5. **Request Context**: Includes request path in error responses
6. **Safe Error Handling**: Handles cases where response has already started

### Implementation

The middleware intercepts all exceptions and converts them to structured ProblemDetails responses:

```csharp
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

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
            
            // Convert exception to ProblemDetails and return appropriate response
            // ...
        }
    }
}
```

## Configuration

### Program.cs Setup

The middleware is registered at the **beginning** of the pipeline to catch all exceptions:

```csharp
using SuperMarketPOS.Api.Extensions;
using SuperMarketPOS.Infrastructure.Middleware;

var builder = WebApplication.CreateBuilder(args);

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

// Configure the HTTP request pipeline.
app.UseGlobalExceptionHandler();  // ?? Must be FIRST (from Infrastructure.Middleware)
app.UseSuperMarketPOSSwagger();
app.UseCorsPolicy();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();
```

**?? Important:** 
- `UseGlobalExceptionHandler()` comes from `SuperMarketPOS.Infrastructure.Middleware` namespace
- It must be called **before** any other middleware to ensure all exceptions are caught
- No wrapper is needed in the API layer - use the Infrastructure extension directly

## Usage in Services

### Before (Without Custom Exceptions)
```csharp
public async Task<LoginResponse> LoginAsync(LoginRequest request)
{
    var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
    
    if (user is null)
        throw new UnauthorizedAccessException("Invalid username or password");
    
    // ... rest of code
}
```

### After (With Custom Exceptions)
```csharp
public async Task<LoginResponse> LoginAsync(LoginRequest request)
{
    var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
    
    if (user is null)
        throw new UnauthorizedException("Invalid username or password");
    
    // ... rest of code
}
```

## Usage in Controllers

### Before (Manual Exception Handling)
```csharp
[HttpPost("login")]
public async Task<IActionResult> Login([FromBody] LoginRequest request)
{
    try
    {
        var response = await _authService.LoginAsync(request);
        return Ok(response);
    }
    catch (UnauthorizedAccessException ex)
    {
        return Unauthorized(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Authentication Failed",
            Detail = ex.Message,
            Instance = HttpContext.Request.Path
        });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unexpected error");
        return StatusCode(500, new ProblemDetails { ... });
    }
}
```

### After (With Global Exception Handler)
```csharp
[HttpPost("login")]
public async Task<IActionResult> Login([FromBody] LoginRequest request)
{
    // Just throw exceptions - middleware handles the rest!
    var response = await _authService.LoginAsync(request);
    return Ok(response);
}
```

**Benefits:**
- ? **Cleaner Controllers**: No try-catch blocks needed
- ? **Consistent Responses**: All errors follow same format
- ? **Centralized Logging**: All exceptions logged in one place
- ? **Easy Maintenance**: Change error format in one location

## Error Response Format

All error responses follow the RFC 7807 ProblemDetails specification:

```json
{
  "type": "URI to error documentation",
  "title": "Human-readable error title",
  "status": 400,
  "detail": "Specific error message",
  "instance": "urn:trace:REQUEST_TRACE_ID",
  "path": "/api/endpoint",
  "errors": {
    // Only for ValidationProblemException
  }
}
```

## Testing Exception Handling

### Unit Testing Custom Exceptions
```csharp
[Fact]
public async Task LoginAsync_WithInvalidCredentials_ThrowsUnauthorizedException()
{
    // Arrange
    var request = new LoginRequest { Username = "invalid", Password = "wrong" };
    
    // Act & Assert
    await Assert.ThrowsAsync<UnauthorizedException>(
        () => _authService.LoginAsync(request)
    );
}
```

### Integration Testing Error Responses
```csharp
[Fact]
public async Task Login_WithInvalidCredentials_Returns401()
{
    // Arrange
    var request = new LoginRequest { Username = "invalid", Password = "wrong" };
    
    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);
    
    // Assert
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    
    var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
    Assert.Equal(401, problem.Status);
    Assert.Equal("Unauthorized", problem.Title);
}
```

## Best Practices

### 1. Use Appropriate Exception Types
```csharp
// ? Good - Use specific exception
if (product == null)
    throw new NotFoundException("Product", productId);

// ? Bad - Generic exception loses context
if (product == null)
    throw new Exception("Product not found");
```

### 2. Provide Meaningful Messages
```csharp
// ? Good - Clear, actionable message
throw new UnauthorizedException("Invalid username or password");

// ? Bad - Vague message
throw new UnauthorizedException("Auth failed");
```

### 3. Don't Expose Sensitive Information
```csharp
// ? Good - Generic message
throw new UnauthorizedException("Invalid username or password");

// ? Bad - Reveals username exists
throw new UnauthorizedException("Password is incorrect");
```

### 4. Log Before Throwing
```csharp
// ? Good - Log then throw
_logger.LogWarning("Login attempt failed for user: {Username}", username);
throw new UnauthorizedException("Invalid username or password");
```

### 5. Use Validation for Input Errors
```csharp
// ? Good - Use FluentValidation for input validation
public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty();
        RuleFor(x => x.Password).MinimumLength(8);
    }
}

// Only use ValidationProblemException for business rule violations
```

## Security Considerations

1. **Don't Expose Stack Traces in Production**: The middleware automatically hides stack traces unless in Development mode

2. **Generic Error Messages**: For authentication, use generic messages to prevent user enumeration:
   ```csharp
   // Good: "Invalid username or password"
   // Bad: "Username not found" or "Password incorrect"
   ```

3. **Trace IDs**: Use trace IDs for debugging without exposing internal details:
   ```json
   {
     "instance": "urn:trace:0HN7AGHD2FGQ0"
   }
   ```

4. **Rate Limiting**: Consider adding rate limiting middleware before exception handler to prevent abuse

## Monitoring and Logging

All exceptions are logged with:
- Exception type and message
- Stack trace
- Request trace ID
- Request path
- User information (if available)

Example log entry:
```
[ERROR] Unhandled exception (TraceId: 0HN7AGHD2FGQ0)
SuperMarketPOS.Core.Exceptions.UnauthorizedException: Invalid username or password
   at SuperMarketPOS.Infrastructure.Services.AuthService.LoginAsync(LoginRequest request)
   at SuperMarketPOS.Api.Controllers.AuthController.Login(LoginRequest request)
```

## Troubleshooting

### Exception Not Caught by Middleware

**Problem:** Custom exception isn't being handled by middleware.

**Solution:** 
1. Ensure `UseExceptionHandling()` is called **first** in middleware pipeline
2. Verify exception inherits from `Exception`
3. Check that exception is being thrown (not swallowed by try-catch)

### Response Already Started Error

**Problem:** Cannot write error response because response has already started.

**Solution:** The middleware handles this gracefully by re-throwing the exception. Ensure you're not writing to the response before the exception occurs.

### Missing Stack Trace in Development

**Problem:** Stack traces not showing in Development mode.

**Solution:** Verify `ASPNETCORE_ENVIRONMENT` is set to "Development" in `launchSettings.json`.

## Summary

The global exception handling system provides:

? **Consistent Error Responses**: All errors follow RFC 7807 ProblemDetails format  
? **Clean Controllers**: No try-catch blocks needed in most cases  
? **Automatic Logging**: All exceptions logged with trace IDs  
? **Environment-Aware**: Different behavior for Development vs Production  
? **Extensible**: Easy to add new custom exception types  
? **Secure**: Doesn't expose sensitive information in production  

The middleware acts as a safety net, catching all unhandled exceptions and converting them to appropriate HTTP responses while maintaining detailed logs for debugging.
