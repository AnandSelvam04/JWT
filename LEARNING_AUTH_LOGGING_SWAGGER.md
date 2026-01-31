# SuperMarketPOS – Learning Notes (Auth, JWT, Serilog, Swagger)

This document is for learning and understanding how **authentication**, **logging**, and **API docs** work in this project. It is written for beginners.

---

## 1. JWT Authentication

### 1.1 What is JWT?

- JWT = JSON Web Token.
- It is a string that proves who the user is.
- The server creates the token after login and signs it with a secret key.
- The client sends this token in each request to access protected APIs.

### 1.2 Where is JWT used in this project?

- Service: `SuperMarketPOS.Infrastructure/Services/AuthService.cs`
- Controller: `SuperMarketPOS.Api/Controllers/AuthController.cs`
- Models/DTOs (names may vary): `User`, `LoginRequest`, `LoginResponse`, `RefreshToken`, `RefreshTokenRequest`.

Authentication is enabled in `Program.cs` by calling the extension method `AddJwtAuthentication(builder.Configuration)` when services are registered.

### 1.3 Login flow (AuthService.LoginAsync)

Steps in `LoginAsync(LoginRequest request)`:

1. **Find active user**
   - Loads user from database by `Username` and checks `IsActive`.
2. **Verify password (hashed)**
   - Uses `PasswordHasher<User>` to compare input password with stored `PasswordHash`.
   - If it fails, an `UnauthorizedException` is thrown.
3. **Create access token (JWT)**
   - Calls `GenerateJwtToken(user, out DateTime expiresAt)`.
   - Returns a signed JWT string and its expiry time.
4. **Create refresh token**
   - Generates a random 64‑byte token with `RandomNumberGenerator.GetBytes(64)`.
   - Saves it in the database with `UserId`, `ExpiresAt`, `CreatedAt`.
5. **Return response**
   - Returns `LoginResponse` with `AccessToken`, `RefreshToken`, and `ExpiresAt`.

### 1.4 How the JWT token is generated

Method: `GenerateJwtToken(User user, out DateTime expiresAt)` in `AuthService`.

Main steps:

- **Read configuration**
  - `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Secret` (or `Jwt:Key`).
- **Build signing key**
  - Tries to treat secret as Base64, if that fails uses UTF‑8 bytes.
  - Checks key length (> 256 bits) for security.
- **Set expiry**
  - Uses `Jwt:ExpiryMinutes` from config to set `expiresAt`.
- **Create claims**
  - Includes: user id, username, role id, and a unique token id (`Jti`).
- **Create and sign the token**
  - Uses `SecurityTokenDescriptor` with issuer, audience, claims, expiry, and `SigningCredentials` (HMAC‑SHA256).
  - Uses `JsonWebTokenHandler` to produce the final token string.

**Idea:**
The JWT contains user info and metadata and is signed with a secret key so the server can verify it has not been changed.

### 1.5 Refresh token flow (AuthService.RefreshAsync)

Steps in `RefreshAsync(RefreshTokenRequest request)`:

1. **Find valid refresh token**
   - Looks up in `RefreshTokens` table by token string.
   - Must not be revoked and must not be expired.
2. **Find user**
   - Loads user by `UserId` from the token and checks that user is active.
3. **Revoke old refresh token**
   - Sets `IsRevoked = true` and keeps record in DB.
4. **Generate new access token**
   - Calls `GenerateJwtToken(user, out expiresAt)` again.
5. **Generate new refresh token**
   - Creates a new random token and saves it.
6. **Return new tokens**
   - Returns a new `LoginResponse` with updated access and refresh tokens.

### 1.6 Revoke refresh token (logout)

Method: `RevokeRefreshTokenAsync(RefreshTokenRequest request)`:

- Finds refresh token in DB by its string.
- If found, sets `IsRevoked = true` and saves changes.
- Can be used during logout or if a token is compromised.

### 1.7 AuthController endpoints

The `AuthController` in `SuperMarketPOS.Api/Controllers/AuthController.cs` exposes the authentication API:

- `POST api/auth/login`
  - Public (`[AllowAnonymous]`).
  - Accepts `LoginRequest` and returns `LoginResponse` (access token + refresh token).
- `POST api/auth/refresh`
  - Public (`[AllowAnonymous]`).
  - Accepts `RefreshTokenRequest` and returns new tokens.
- `POST api/auth/logout`
  - Secured (`[Authorize]`).
  - Revokes the refresh token in the body.
- `GET api/auth/validate`
  - Secured (`[Authorize]`).
  - Returns basic info that the current access token is valid.
- `GET api/auth/me`
  - Secured (`[Authorize]`).
  - Returns user information read from the JWT claims (user id, username, role).

---

## 2. Serilog (Logging)

> This section describes the typical pattern used with Serilog in ASP.NET Core. Your `Program.cs` may be similar.

### 2.1 What Serilog does

- Writes structured logs (key‑value data instead of plain text only).
- Helps you see:
  - When users call APIs (for example, login attempts).
  - Errors and exceptions.
  - General behavior of the application.

### 2.2 Existing Serilog setup (Program.cs)

In this solution, Serilog is configured at the very top of `Program.cs`:

```csharp
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .Build())
    .CreateLogger();
```

Then Serilog is plugged into ASP.NET Core logging with:

```csharp
builder.Host.UseSerilog();
```

There is also commented code showing how to enable Serilog request logging middleware (`app.UseSerilogRequestLogging(...)`). You can uncomment it later when you are comfortable with the basics.

### 2.3 Using logging in controllers/services

Example:

```csharp
public class AuthController : ControllerBase
{
    private readonly ILogger<AuthController> _logger;

    public AuthController(ILogger<AuthController> logger)
    {
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        _logger.LogInformation("Login attempt for {Username}", request.Username);
        // Call AuthService and return result
    }
}
```

- `LogInformation`, `LogWarning`, and `LogError` are used for different levels.
- Place logs around important actions (login, refresh, errors, DB changes).

---

## 3. Swagger (API Documentation)

### 3.1 What Swagger does

- Auto‑generates documentation for your API.
- Shows all routes, parameters, and responses.
- Provides a web UI to test APIs in the browser.

### 3.2 Typical Swagger setup (Program.cs)

Common configuration:

```csharp
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseAuthentication();
// app.UseAuthorization();
// app.MapControllers();
```

- Run the application.
- Open `/swagger` in the browser (for example `https://localhost:5001/swagger`).

### 3.3 Swagger with JWT auth

You can configure Swagger to allow entering a JWT token so you can test secured endpoints:

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {your JWT token}'"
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
            new string[] {}
        }
    });
});
```

Then in Swagger UI:

- Click the `Authorize` button.
- Paste `Bearer YOUR_TOKEN_HERE`.
- Call secured endpoints.

---

## 4. Configuration overview

Typical `appsettings.json` entries (simplified):

```json
{
  "Jwt": {
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "Secret": "your-very-strong-secret-key-or-base64",
    "ExpiryMinutes": 60
  },
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": { "path": "logs/log-.txt", "rollingInterval": "Day" }
      }
    ]
  }
}
```

- Keep secrets (like JWT secret) out of source control in real projects (use user secrets or environment variables).

---

## 5. Quick checklist for understanding

- [ ] I understand what a JWT is and why it is signed.
- [ ] I can follow the `LoginAsync` method step by step.
- [ ] I know how refresh tokens are stored and used.
- [ ] I know how Serilog helps me see what is happening.
- [ ] I can open Swagger UI and test endpoints.

Use this file as a guide while reading `AuthService`, `AuthController`, and `Program.cs` to connect theory to your actual code.
