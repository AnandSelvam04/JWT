# Admin Creation Process

## Overview

This document provides a comprehensive guide to the admin user creation functionality in SuperMarketPOS API. It covers the complete implementation from database setup to API usage, including role-based authorization and security measures.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Database Setup](#database-setup)
3. [Implementation Components](#implementation-components)
4. [Admin User Creation Flow](#admin-user-creation-flow)
5. [API Usage](#api-usage)
6. [Security Features](#security-features)
7. [Validation Rules](#validation-rules)
8. [Error Handling](#error-handling)
9. [Testing Guide](#testing-guide)
10. [Troubleshooting](#troubleshooting)

---

## Architecture Overview

The admin creation process follows **Clean Architecture** principles with clear separation of concerns:

```
???????????????????????????????????????????????????????????????
?                     Presentation Layer                      ?
?  SuperMarketPOS.Api/Controllers/AdminController.cs          ?
?  - POST /api/admin/users (CreateUser endpoint)              ?
?  - [AuthorizeRoles(Roles.Admin)] attribute                  ?
???????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????
?                      Application Layer                      ?
?  SuperMarketPOS.Core/                                       ?
?  - DTOs/User/CreateUserRequest.cs                           ?
?  - Validators/User/CreateUserRequestValidator.cs            ?
?  - Interfaces/IUserManagementService.cs                     ?
?  - Constants/Roles.cs                                       ?
???????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????
?                    Infrastructure Layer                     ?
?  SuperMarketPOS.Infrastructure/                             ?
?  - Services/UserManagementService.cs                        ?
?  - Persistence/AppDbContext.cs                              ?
?  - Persistence/Configurations/RoleConfiguration.cs          ?
???????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????
?                       Domain Layer                          ?
?  SuperMarketPOS.Model/                                      ?
?  - Auth/User.cs                                             ?
?  - Auth/Role.cs                                             ?
???????????????????????????????????????????????????????????????
```

---

## Database Setup

### 1. Roles Table

The roles table stores available user roles with seeded data.

**Entity Framework Configuration** (`RoleConfiguration.cs`):
```csharp
public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        
        builder.HasKey(r => r.Id);
        
        builder.Property(r => r.Id)
            .HasColumnName("role_id")
            .ValueGeneratedOnAdd();
            
        builder.Property(r => r.RoleName)
            .HasColumnName("role_name")
            .HasMaxLength(50)
            .IsRequired();

        // Seed default roles
        builder.HasData(
            new Role { Id = 1, RoleName = "Admin" },
            new Role { Id = 2, RoleName = "Cashier" }
        );
    }
}
```

**Database Schema**:
```sql
CREATE TABLE roles (
    role_id SERIAL PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE
);

-- Seeded Data
INSERT INTO roles (role_id, role_name) VALUES 
    (1, 'Admin'),
    (2, 'Cashier');
```

### 2. Users Table

The users table stores user credentials and role associations.

**Database Schema**:
```sql
CREATE TABLE users (
    user_id SERIAL PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    role_id INTEGER NOT NULL REFERENCES roles(role_id),
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Index for performance
CREATE INDEX idx_users_username ON users(username);
CREATE INDEX idx_users_role_id ON users(role_id);
```

### 3. Database Migration

Run migrations to create tables with seed data:

```bash
# Add migration
dotnet ef migrations add AddUserManagement --project SuperMarketPOS.Infrastructure --startup-project SuperMarketPOS.Api

# Update database
dotnet ef database update --project SuperMarketPOS.Infrastructure --startup-project SuperMarketPOS.Api
```

**Verify Seeded Data**:
```sql
SELECT * FROM roles;
-- Expected Output:
-- role_id | role_name
-- --------+----------
--       1 | Admin
--       2 | Cashier
```

---

## Implementation Components

### 1. Role Model (`SuperMarketPOS.Model/Auth/Role.cs`)

```csharp
namespace SuperMarketPOS.Model.Auth
{
    public class Role
    {
        public int Id { get; set; }
        public string RoleName { get; set; } = string.Empty;
    }
}
```

### 2. Roles Constants (`SuperMarketPOS.Core/Constants/Roles.cs`)

```csharp
namespace SuperMarketPOS.Core.Constants
{
    public static class Roles
    {
        public const string Admin = "1";      // Maps to role_id in database
        public const string Cashier = "2";    // Maps to role_id in database
    }
}
```

**Why String Values?**
- JWT claims are string-based
- Direct comparison in authorization attributes
- Matches role_id from database for validation

### 3. CreateUserRequest DTO (`SuperMarketPOS.Core/DTOs/User/CreateUserRequest.cs`)

```csharp
namespace SuperMarketPOS.Core.DTOs.User
{
    public class CreateUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
```

### 4. UserResponse DTO (`SuperMarketPOS.Core/DTOs/User/UserResponse.cs`)

```csharp
namespace SuperMarketPOS.Core.DTOs.User
{
    public class UserResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
```

### 5. Validation (`SuperMarketPOS.Core/Validators/User/CreateUserRequestValidator.cs`)

```csharp
using FluentValidation;
using SuperMarketPOS.Core.DTOs.User;

namespace SuperMarketPOS.Core.Validators.User
{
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
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters")
                .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
                .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
                .Matches("[0-9]").WithMessage("Password must contain at least one digit")
                .Matches("[^a-zA-Z0-9]")
                    .WithMessage("Password must contain at least one special character");

            RuleFor(x => x.RoleId)
                .GreaterThan(0).WithMessage("Role ID must be greater than 0");

            RuleFor(x => x.IsActive)
                .NotNull().WithMessage("IsActive must be specified");
        }
    }
}
```

### 6. Authorization Attribute (`SuperMarketPOS.Api/Authorization/AuthorizeRolesAttribute.cs`)

```csharp
using Microsoft.AspNetCore.Authorization;

namespace SuperMarketPOS.Api.Authorization
{
    public class AuthorizeRolesAttribute : AuthorizeAttribute
    {
        public AuthorizeRolesAttribute(params string[] roles)
        {
            Roles = string.Join(",", roles);
        }
    }
}
```

**Usage**:
```csharp
[AuthorizeRoles(Roles.Admin)]                    // Admin only
[AuthorizeRoles(Roles.Admin, Roles.Cashier)]    // Admin or Cashier
```

### 7. User Management Service (`SuperMarketPOS.Infrastructure/Services/UserManagementService.cs`)

**CreateUserAsync Implementation**:
```csharp
public async Task<UserResponse> CreateUserAsync(CreateUserRequest request)
{
    _logger.LogInformation("Creating user with username: {Username}", request.Username);

    // 1?? Check if username already exists
    var existingUser = await _db.Users
        .FirstOrDefaultAsync(u => u.Username == request.Username);

    if (existingUser is not null)
    {
        _logger.LogWarning("Username {Username} already exists", request.Username);
        throw new ValidationProblemException("Username", "Username is already taken");
    }

    // 2?? Validate that the role exists
    var roleExists = await _db.Roles.AnyAsync(r => r.Id == request.RoleId);
    if (!roleExists)
    {
        _logger.LogWarning("Role {RoleId} does not exist", request.RoleId);
        throw new NotFoundException($"Role with ID '{request.RoleId}' was not found");
    }

    // 3?? Create new user with hashed password
    var user = new User
    {
        Username = request.Username,
        PasswordHash = _hasher.HashPassword(null!, request.Password),
        RoleId = request.RoleId,
        IsActive = request.IsActive,
        CreatedAt = DateTime.UtcNow
    };

    _db.Users.Add(user);
    await _db.SaveChangesAsync();

    _logger.LogInformation("User created successfully with ID: {UserId}", user.Id);

    // 4?? Fetch user with role name for response
    var createdUser = await _db.Users
        .Where(u => u.Id == user.Id)
        .Select(u => new UserResponse
        {
            UserId = u.Id,
            Username = u.Username,
            RoleId = u.RoleId,
            RoleName = _db.Roles.First(r => r.Id == u.RoleId).RoleName,
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt
        })
        .FirstAsync();

    return createdUser;
}
```

### 8. Admin Controller (`SuperMarketPOS.Api/Controllers/AdminController.cs`)

**CreateUser Endpoint**:
```csharp
[HttpPost("users")]
[ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
{
    if (!ModelState.IsValid)
    {
        _logger.LogWarning("Create user request validation failed for username: {Username}", 
            request.Username);
        return BadRequest(ModelState);
    }

    _logger.LogInformation("Admin creating user: {Username} with role: {RoleId}", 
        request.Username, request.RoleId);

    var user = await _userManagementService.CreateUserAsync(request);

    _logger.LogInformation("User created successfully: {UserId} - {Username}", 
        user.UserId, user.Username);

    return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
}
```

### 9. Service Registration (`SuperMarketPOS.Api/Extensions/ServiceRegisterExtension.cs`)

```csharp
public static IServiceCollection AddApplicationServices(this IServiceCollection services)
{
    // User management services
    services.AddScoped<IUserManagementService, UserManagementService>();
    services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
    services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
    services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();

    // Auth services
    services.AddScoped<IAuthService, AuthService>();
    services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();

    return services;
}
```

---

## Admin User Creation Flow

### Complete Flow Diagram

```
???????????????????????????????????????????????????????????????????
? 1. AUTHENTICATION                                               ?
?    Admin logs in ? Receives JWT with role claim = "1"          ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 2. CREATE USER REQUEST                                          ?
?    POST /api/admin/users                                        ?
?    Headers: Authorization: Bearer <jwt_with_role_1>             ?
?    Body: { username, password, roleId, isActive }               ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 3. AUTHORIZATION CHECK (AdminController)                        ?
?    [Authorize] ? Validates JWT signature & expiration           ?
?    [AuthorizeRoles(Roles.Admin)] ? Checks role claim = "1"     ?
?    ? If role ? "1" ? Return 403 Forbidden                     ?
?    ? If role = "1" ? Continue                                 ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 4. MODELSTATE VALIDATION (AdminController)                      ?
?    Checks: ModelState.IsValid                                   ?
?    ? If invalid ? Return 400 with validation errors           ?
?    ? If valid ? Continue                                      ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 5. FLUENTVALIDATION (CreateUserRequestValidator)                ?
?    ? Username: 3-50 chars, alphanumeric + ._@-                ?
?    ? Password: 8+ chars, uppercase, lowercase, digit, special ?
?    ? RoleId: > 0                                              ?
?    ? IsActive: not null                                       ?
?    ? If validation fails ? Throw ValidationProblemException   ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 6. BUSINESS VALIDATION (UserManagementService)                  ?
?    Step 1: Check username uniqueness                            ?
?           ? Query: SELECT * FROM users WHERE username = ?       ?
?           ? If exists ? Throw ValidationProblemException        ?
?    Step 2: Validate role exists                                 ?
?           ? Query: SELECT * FROM roles WHERE role_id = ?        ?
?           ? If not exists ? Throw NotFoundException             ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 7. PASSWORD HASHING (UserManagementService)                     ?
?    PasswordHasher<User>.HashPassword(user, plainPassword)       ?
?    Algorithm: PBKDF2 with salt                                  ?
?    Output: Hashed password string                               ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 8. USER CREATION (UserManagementService)                        ?
?    INSERT INTO users (username, password_hash, role_id,         ?
?                       is_active, created_at)                    ?
?    VALUES (?, ?, ?, ?, CURRENT_TIMESTAMP)                       ?
?    RETURNING user_id                                            ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 9. FETCH WITH ROLE NAME (UserManagementService)                 ?
?    SELECT u.user_id, u.username, u.role_id, r.role_name,        ?
?           u.is_active, u.created_at                             ?
?    FROM users u                                                 ?
?    INNER JOIN roles r ON u.role_id = r.role_id                 ?
?    WHERE u.user_id = ?                                          ?
???????????????????????????????????????????????????????????????????
                            ?
                            ?
???????????????????????????????????????????????????????????????????
? 10. RESPONSE (AdminController)                                  ?
?     Status: 201 Created                                         ?
?     Location: /api/admin/users/{userId}                         ?
?     Body: UserResponse {                                        ?
?       userId, username, roleId, roleName, isActive, createdAt   ?
?     }                                                            ?
???????????????????????????????????????????????????????????????????
```

### Step-by-Step Walkthrough

#### Step 1: Admin Authentication

```bash
POST /api/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "AdminPass123!"
}
```

**Response**:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "xyz123...",
  "expiresAt": "2024-01-20T15:30:00Z"
}
```

**JWT Decoded Payload**:
```json
{
  "sub": "1",
  "name": "admin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1",
  "jti": "abc-def-123",
  "exp": 1705761000,
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers"
}
```

#### Step 2: Create User Request

```bash
POST /api/admin/users
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "username": "cashier01",
  "password": "Cashier123!",
  "roleId": 2,
  "isActive": true
}
```

#### Step 3: Authorization Verification

```csharp
// AdminController class level
[Authorize]                        // ? JWT valid & not expired
[AuthorizeRoles(Roles.Admin)]     // ? role claim = "1"
public class AdminController : ControllerBase
```

**Authorization Logic**:
1. ASP.NET Core validates JWT signature using configured secret key
2. Checks expiration (`exp` claim)
3. Extracts `role` claim from JWT
4. Compares role claim ("1") with required role (`Roles.Admin` = "1")
5. If match ? Allow; else ? 403 Forbidden

#### Step 4: FluentValidation Check

```csharp
// Executed automatically by ASP.NET Core
CreateUserRequestValidator.Validate(request)

// Checks:
? Username: "cashier01" (valid, 9 chars, alphanumeric)
? Password: "Cashier123!" (valid, 11 chars, has uppercase, lowercase, digit, special)
? RoleId: 2 (valid, > 0)
? IsActive: true (not null)
```

#### Step 5: Business Validation

```csharp
// UserManagementService.CreateUserAsync()

// Check 1: Username uniqueness
var existingUser = await _db.Users
    .FirstOrDefaultAsync(u => u.Username == "cashier01");
// Result: null (username available)

// Check 2: Role exists
var roleExists = await _db.Roles.AnyAsync(r => r.Id == 2);
// Result: true (Cashier role exists)
```

#### Step 6: Password Hashing

```csharp
var hashedPassword = _hasher.HashPassword(null!, "Cashier123!");

// Example Output:
// "AQAAAAIAAYagAAAAEJp9... (base64 encoded hash with salt)"
```

#### Step 7: Database Insert

```sql
INSERT INTO users (username, password_hash, role_id, is_active, created_at)
VALUES ('cashier01', 'AQAAAAIAAYagAAAAEJp9...', 2, true, '2024-01-20 14:30:00')
RETURNING user_id;

-- Returns: user_id = 5
```

#### Step 8: Fetch with Role Name

```sql
SELECT u.user_id, u.username, u.role_id, r.role_name, u.is_active, u.created_at
FROM users u
INNER JOIN roles r ON u.role_id = r.role_id
WHERE u.user_id = 5;
```

**Query Result**:
| user_id | username | role_id | role_name | is_active | created_at |
|---------|----------|---------|-----------|-----------|------------|
| 5 | cashier01 | 2 | Cashier | true | 2024-01-20 14:30:00 |

#### Step 9: HTTP Response

```http
HTTP/1.1 201 Created
Location: /api/admin/users/5
Content-Type: application/json

{
  "userId": 5,
  "username": "cashier01",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-20T14:30:00Z"
}
```

---

## API Usage

### cURL Examples

#### Create Admin User

```bash
curl -X POST https://localhost:7001/api/admin/users \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "admin02",
    "password": "SecureAdmin456!",
    "roleId": 1,
    "isActive": true
  }'
```

**Success Response (201 Created)**:
```json
{
  "userId": 15,
  "username": "admin02",
  "roleId": 1,
  "roleName": "Admin",
  "isActive": true,
  "createdAt": "2024-01-20T14:45:00Z"
}
```

#### Create Cashier User

```bash
curl -X POST https://localhost:7001/api/admin/users \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "cashier05",
    "password": "CashierPass789!",
    "roleId": 2,
    "isActive": true
  }'
```

**Success Response (201 Created)**:
```json
{
  "userId": 16,
  "username": "cashier05",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-20T14:50:00Z"
}
```

#### Create Inactive User

```bash
curl -X POST https://localhost:7001/api/admin/users \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "tempuser",
    "password": "TempPass123!",
    "roleId": 2,
    "isActive": false
  }'
```

**Success Response (201 Created)**:
```json
{
  "userId": 17,
  "username": "tempuser",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": false,
  "createdAt": "2024-01-20T14:55:00Z"
}
```

### Postman Collection

**Request Setup**:
1. Method: `POST`
2. URL: `{{baseUrl}}/api/admin/users`
3. Headers:
   - `Authorization`: `Bearer {{adminToken}}`
   - `Content-Type`: `application/json`
4. Body (raw JSON):
```json
{
  "username": "{{newUsername}}",
  "password": "{{newPassword}}",
  "roleId": {{roleId}},
  "isActive": true
}
```

**Environment Variables**:
```json
{
  "baseUrl": "https://localhost:7001",
  "adminToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "newUsername": "cashier10",
  "newPassword": "CashierPass123!",
  "roleId": 2
}
```

### JavaScript/TypeScript (Angular)

```typescript
interface CreateUserRequest {
  username: string;
  password: string;
  roleId: number;
  isActive: boolean;
}

interface UserResponse {
  userId: number;
  username: string;
  roleId: number;
  roleName: string;
  isActive: boolean;
  createdAt: string;
}

async function createUser(request: CreateUserRequest): Promise<UserResponse> {
  const token = localStorage.getItem('accessToken');
  
  const response = await fetch('https://localhost:7001/api/admin/users', {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    },
    body: JSON.stringify(request)
  });

  if (!response.ok) {
    const error = await response.json();
    throw new Error(error.detail || 'Failed to create user');
  }

  return await response.json();
}

// Usage
try {
  const newUser = await createUser({
    username: 'cashier15',
    password: 'SecurePass123!',
    roleId: 2,
    isActive: true
  });
  
  console.log('User created:', newUser);
  // Output: { userId: 20, username: 'cashier15', roleName: 'Cashier', ... }
} catch (error) {
  console.error('Error creating user:', error);
}
```

---

## Security Features

### 1. Password Hashing

**Algorithm**: PBKDF2 (ASP.NET Core Identity PasswordHasher)

**Process**:
```csharp
var hasher = new PasswordHasher<User>();
string hashedPassword = hasher.HashPassword(user, plainPassword);

// Output Format: {version}.{iterations}.{salt}.{hash}
// Example: "AQAAAAIAAYagAAAAEJp9XYZ... (base64 encoded)"
```

**Security Features**:
- ? Salted: Unique salt per password
- ? Iterated: Multiple hashing rounds (default: 100,000 iterations)
- ? Secure: Resistant to rainbow table attacks
- ? Upgradeable: Supports algorithm versioning

**Verification**:
```csharp
var result = hasher.VerifyHashedPassword(user, storedHash, providedPassword);

// Returns:
// - PasswordVerificationResult.Success: Password matches
// - PasswordVerificationResult.Failed: Password doesn't match
// - PasswordVerificationResult.SuccessRehashNeeded: Matches but needs upgrade
```

### 2. JWT Role Claims

**Token Generation** (`AuthService.GenerateJwtToken`):
```csharp
var claims = new Dictionary<string, object>
{
    [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),        // User ID
    [JwtRegisteredClaimNames.Name] = user.Username,            // Username
    [ClaimTypes.Role] = user.RoleId.ToString(),                // ?? ROLE CLAIM
    [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()  // Token ID
};
```

**Authorization Check**:
```csharp
// 1. JWT validated by ASP.NET Core middleware
// 2. Claims extracted and populated into HttpContext.User
// 3. AuthorizeRoles checks User.IsInRole(requiredRole)

[AuthorizeRoles(Roles.Admin)]  // Requires role claim = "1"
public async Task<IActionResult> CreateUser(...)
```

### 3. Role-Based Access Control (RBAC)

**Authorization Matrix**:

| Endpoint | Admin (Role 1) | Cashier (Role 2) |
|----------|----------------|------------------|
| POST /api/admin/users | ? Allowed | ? 403 Forbidden |
| PUT /api/admin/users/{id}/password | ? Allowed | ? 403 Forbidden |
| GET /api/admin/users | ? Allowed | ? 403 Forbidden |
| POST /api/pos/transactions | ? Allowed | ? Allowed (future) |

**Implementation**:
```csharp
// Controller level - All endpoints require Admin
[Authorize]
[AuthorizeRoles(Roles.Admin)]
public class AdminController : ControllerBase

// Endpoint level - Specific role requirements
[AuthorizeRoles(Roles.Admin, Roles.Cashier)]  // Either role allowed
public async Task<IActionResult> GetReports(...)
```

### 4. Username Uniqueness Enforcement

**Database Level**:
```sql
-- PostgreSQL unique constraint
ALTER TABLE users ADD CONSTRAINT uq_users_username UNIQUE (username);
```

**Application Level**:
```csharp
var existingUser = await _db.Users
    .FirstOrDefaultAsync(u => u.Username == request.Username);

if (existingUser is not null)
{
    throw new ValidationProblemException("Username", "Username is already taken");
}
```

**Benefits**:
- Prevents duplicate accounts
- Database constraint as last line of defense
- Clear error messaging to users

### 5. Role Validation

**Prevents Orphaned Users**:
```csharp
var roleExists = await _db.Roles.AnyAsync(r => r.Id == request.RoleId);

if (!roleExists)
{
    throw new NotFoundException($"Role with ID '{request.RoleId}' was not found");
}
```

**Referential Integrity**:
```sql
-- Foreign key constraint
ALTER TABLE users 
ADD CONSTRAINT fk_users_roles 
FOREIGN KEY (role_id) REFERENCES roles(role_id);
```

### 6. Secure Logging

**Sensitive Data Protection**:
```csharp
// ? DO: Log username (non-sensitive)
_logger.LogInformation("Creating user with username: {Username}", request.Username);

// ? DON'T: Log password (sensitive)
// _logger.LogInformation("Password: {Password}", request.Password);  // NEVER DO THIS

// ? DO: Log user ID after creation
_logger.LogInformation("User created successfully with ID: {UserId}", user.Id);
```

**Serilog Configuration** (appsettings.json):
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft.AspNetCore": "Warning",
        "System": "Warning"
      }
    },
    "Properties": {
      "Application": "SuperMarketPOS"
    }
  }
}
```

---

## Validation Rules

### Username Validation

| Rule | Value | Validation Message |
|------|-------|-------------------|
| Required | Yes | "Username is required" |
| Min Length | 3 characters | "Username must be at least 3 characters" |
| Max Length | 50 characters | "Username must not exceed 50 characters" |
| Pattern | `^[a-zA-Z0-9._@-]+$` | "Username can only contain letters, numbers, and ._@- characters" |
| Uniqueness | Must be unique | "Username is already taken" |

**Valid Examples**:
- ? `john.doe`
- ? `admin_01`
- ? `cashier@store`
- ? `user-123`

**Invalid Examples**:
- ? `ab` (too short)
- ? `user name` (contains space)
- ? `user#123` (# not allowed)
- ? `admin` (if already exists)

### Password Validation

| Rule | Value | Validation Message |
|------|-------|-------------------|
| Required | Yes | "Password is required" |
| Min Length | 8 characters | "Password must be at least 8 characters" |
| Max Length | 100 characters | "Password must not exceed 100 characters" |
| Uppercase | At least 1 | "Password must contain at least one uppercase letter" |
| Lowercase | At least 1 | "Password must contain at least one lowercase letter" |
| Digit | At least 1 | "Password must contain at least one digit" |
| Special Character | At least 1 | "Password must contain at least one special character" |

**Valid Examples**:
- ? `Password123!`
- ? `SecureP@ss1`
- ? `MyPass#2024`
- ? `Admin$789Xyz`

**Invalid Examples**:
- ? `pass123` (no uppercase, no special)
- ? `PASSWORD!` (no lowercase, no digit)
- ? `Password` (no digit, no special)
- ? `Pass1!` (too short)

**Password Strength Recommendations**:
- ?? **Strong**: 12+ characters, mixed case, numbers, special chars
- ?? **Medium**: 8-11 characters, meets minimum requirements
- ?? **Weak**: Below minimum requirements

### RoleId Validation

| Rule | Value | Validation Message |
|------|-------|-------------------|
| Required | Yes | "Role ID must be greater than 0" |
| Min Value | > 0 | "Role ID must be greater than 0" |
| Exists in DB | Yes | "Role with ID '{id}' was not found" |

**Valid Values**:
- ? `1` (Admin - if seeded)
- ? `2` (Cashier - if seeded)

**Invalid Values**:
- ? `0` (not greater than 0)
- ? `-1` (negative)
- ? `999` (doesn't exist in roles table)

### IsActive Validation

| Rule | Value | Validation Message |
|------|-------|-------------------|
| Required | Yes | "IsActive must be specified" |
| Type | Boolean | Type mismatch error |

**Valid Values**:
- ? `true`
- ? `false`

**Invalid Values**:
- ? `null`
- ? `"true"` (string instead of boolean)

---

## Error Handling

All errors follow **RFC 7807 ProblemDetails** format via the global exception handling middleware.

### 400 Bad Request - Validation Errors

**Scenario 1: FluentValidation Failure**

**Request**:
```json
{
  "username": "ab",
  "password": "weak",
  "roleId": 0,
  "isActive": true
}
```

**Response**:
```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/admin/users",
  "errors": {
    "Username": [
      "Username must be at least 3 characters"
    ],
    "Password": [
      "Password must be at least 8 characters",
      "Password must contain at least one uppercase letter",
      "Password must contain at least one digit",
      "Password must contain at least one special character"
    ],
    "RoleId": [
      "Role ID must be greater than 0"
    ]
  }
}
```

**Scenario 2: Username Already Exists**

**Request**:
```json
{
  "username": "admin",
  "password": "ValidPass123!",
  "roleId": 1,
  "isActive": true
}
```

**Response**:
```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Validation Error",
  "status": 400,
  "detail": "Username validation failed.",
  "instance": "/api/admin/users",
  "errors": {
    "Username": [
      "Username is already taken"
    ]
  }
}
```

### 401 Unauthorized - Authentication Required

**Scenario**: Missing or invalid JWT token

**Request**:
```bash
POST /api/admin/users
# No Authorization header
```

**Response**:
```json
{
  "type": "https://httpstatuses.com/401",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Authentication required. Please provide a valid JWT token.",
  "instance": "/api/admin/users"
}
```

### 403 Forbidden - Insufficient Permissions

**Scenario**: Cashier tries to create user

**Request**:
```bash
POST /api/admin/users
Authorization: Bearer <cashier_jwt_token>  # role claim = "2"
Content-Type: application/json
{
  "username": "newuser",
  "password": "ValidPass123!",
  "roleId": 2,
  "isActive": true
}
```

**Response**:
```json
{
  "type": "https://httpstatuses.com/403",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have permission to access this resource. Admin role required.",
  "instance": "/api/admin/users"
}
```

### 404 Not Found - Invalid Role

**Scenario**: RoleId doesn't exist in database

**Request**:
```json
{
  "username": "newuser",
  "password": "ValidPass123!",
  "roleId": 999,
  "isActive": true
}
```

**Response**:
```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Not Found",
  "status": 404,
  "detail": "Role with ID '999' was not found.",
  "instance": "/api/admin/users"
}
```

### 500 Internal Server Error

**Scenario**: Database connection failure or unexpected exception

**Response**:
```json
{
  "type": "https://httpstatuses.com/500",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "An unexpected error occurred while processing your request.",
  "instance": "/api/admin/users",
  "traceId": "00-abc123def456-789-00"
}
```

---

## Testing Guide

### Unit Testing (Service Layer)

**Test UserManagementService.CreateUserAsync**:

```csharp
using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using SuperMarketPOS.Infrastructure.Services;

public class UserManagementServiceTests
{
    [Fact]
    public async Task CreateUserAsync_ValidRequest_CreatesUser()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb")
            .Options;

        using var context = new AppDbContext(options);
        
        // Seed roles
        context.Roles.Add(new Role { Id = 1, RoleName = "Admin" });
        context.Roles.Add(new Role { Id = 2, RoleName = "Cashier" });
        await context.SaveChangesAsync();

        var logger = Mock.Of<ILogger<UserManagementService>>();
        var service = new UserManagementService(context, logger);

        var request = new CreateUserRequest
        {
            Username = "testuser",
            Password = "TestPass123!",
            RoleId = 2,
            IsActive = true
        };

        // Act
        var result = await service.CreateUserAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("testuser", result.Username);
        Assert.Equal(2, result.RoleId);
        Assert.Equal("Cashier", result.RoleName);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateUsername_ThrowsValidationException()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb2")
            .Options;

        using var context = new AppDbContext(options);
        
        context.Roles.Add(new Role { Id = 2, RoleName = "Cashier" });
        context.Users.Add(new User 
        { 
            Username = "duplicate", 
            PasswordHash = "hash",
            RoleId = 2,
            IsActive = true 
        });
        await context.SaveChangesAsync();

        var logger = Mock.Of<ILogger<UserManagementService>>();
        var service = new UserManagementService(context, logger);

        var request = new CreateUserRequest
        {
            Username = "duplicate",
            Password = "TestPass123!",
            RoleId = 2,
            IsActive = true
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationProblemException>(
            () => service.CreateUserAsync(request)
        );
    }

    [Fact]
    public async Task CreateUserAsync_InvalidRole_ThrowsNotFoundException()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb3")
            .Options;

        using var context = new AppDbContext(options);
        
        var logger = Mock.Of<ILogger<UserManagementService>>();
        var service = new UserManagementService(context, logger);

        var request = new CreateUserRequest
        {
            Username = "testuser",
            Password = "TestPass123!",
            RoleId = 999,  // Non-existent role
            IsActive = true
        };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => service.CreateUserAsync(request)
        );
    }
}
```

### Integration Testing (Controller + Service)

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Headers;
using System.Net.Http.Json;

public class AdminControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AdminControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateUser_AsAdmin_ReturnsCreated()
    {
        // Arrange
        var adminToken = await GetAdminToken();
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", adminToken);

        var request = new CreateUserRequest
        {
            Username = "integrationtest",
            Password = "IntTest123!",
            RoleId = 2,
            IsActive = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/admin/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Equal("integrationtest", user.Username);
    }

    [Fact]
    public async Task CreateUser_AsCashier_ReturnsForbidden()
    {
        // Arrange
        var cashierToken = await GetCashierToken();
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", cashierToken);

        var request = new CreateUserRequest
        {
            Username = "shouldfail",
            Password = "TestPass123!",
            RoleId = 2,
            IsActive = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/admin/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<string> GetAdminToken()
    {
        var loginRequest = new LoginRequest 
        { 
            Username = "admin", 
            Password = "AdminPass123!" 
        };
        
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();
        
        return loginResponse!.AccessToken;
    }

    private async Task<string> GetCashierToken()
    {
        var loginRequest = new LoginRequest 
        { 
            Username = "cashier01", 
            Password = "Cashier123!" 
        };
        
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();
        
        return loginResponse!.AccessToken;
    }
}
```

### Manual Testing with Swagger

1. **Navigate to Swagger UI**:
   ```
   https://localhost:7001/swagger
   ```

2. **Authenticate**:
   - Click "Authorize" button (top right)
   - Obtain JWT token from `/api/auth/login`
   - Enter: `Bearer <your_jwt_token>`
   - Click "Authorize"

3. **Test Create User**:
   - Expand `POST /api/admin/users`
   - Click "Try it out"
   - Enter request body:
     ```json
     {
       "username": "swaggertest",
       "password": "SwaggerTest123!",
       "roleId": 2,
       "isActive": true
     }
     ```
   - Click "Execute"
   - Verify 201 Created response

4. **Verify User Created**:
   - Expand `GET /api/admin/users`
   - Click "Try it out" ? "Execute"
   - Find "swaggertest" in the response list

---

## Troubleshooting

### Issue 1: 401 Unauthorized

**Symptoms**:
```json
{
  "type": "https://httpstatuses.com/401",
  "title": "Unauthorized",
  "status": 401
}
```

**Possible Causes & Solutions**:

1. **Missing Authorization Header**
   ```bash
   # ? Wrong
   curl -X POST https://localhost:7001/api/admin/users
   
   # ? Correct
   curl -X POST https://localhost:7001/api/admin/users \
     -H "Authorization: Bearer <your_jwt_token>"
   ```

2. **Expired Token**
   - JWT tokens expire after 60 minutes (default)
   - Solution: Obtain new token via `/api/auth/login` or `/api/auth/refresh`

3. **Invalid Token Format**
   ```bash
   # ? Wrong
   -H "Authorization: <jwt_token>"
   
   # ? Correct
   -H "Authorization: Bearer <jwt_token>"
   ```

4. **JWT Secret Mismatch**
   - Check `appsettings.json`: `Jwt:Secret` matches between environments
   - Ensure secret is >256 bits (32+ characters or base64)

### Issue 2: 403 Forbidden

**Symptoms**:
```json
{
  "type": "https://httpstatuses.com/403",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have permission to access this resource"
}
```

**Possible Causes & Solutions**:

1. **Cashier Token Used**
   - Only Admin (role_id = 1) can access `/api/admin/*` endpoints
   - Solution: Login with admin credentials

2. **Verify Token Role Claim**
   - Decode JWT at [jwt.io](https://jwt.io)
   - Check `role` claim value:
     - `"1"` = Admin ?
     - `"2"` = Cashier ?

3. **Database Role Mismatch**
   ```sql
   -- Verify user's role in database
   SELECT user_id, username, role_id FROM users WHERE username = 'youruser';
   
   -- If role_id = 2, promote to admin:
   UPDATE users SET role_id = 1 WHERE username = 'youruser';
   ```
   - After database change, user must re-login to get new token

### Issue 3: 400 Bad Request - Username Already Taken

**Symptoms**:
```json
{
  "errors": {
    "Username": ["Username is already taken"]
  }
}
```

**Solutions**:

1. **Check Existing Users**
   ```sql
   SELECT * FROM users WHERE username = 'desired_username';
   ```

2. **Use Different Username**
   ```json
   {
     "username": "cashier02",  // Instead of cashier01
     "password": "CashierPass123!",
     "roleId": 2,
     "isActive": true
   }
   ```

3. **Delete Existing User (if test data)**
   ```sql
   DELETE FROM users WHERE username = 'test_user';
   ```

### Issue 4: 404 Not Found - Invalid Role

**Symptoms**:
```json
{
  "detail": "Role with ID '3' was not found."
}
```

**Solutions**:

1. **Verify Available Roles**
   ```sql
   SELECT * FROM roles;
   -- Should return:
   -- 1 | Admin
   -- 2 | Cashier
   ```

2. **Use Valid RoleId**
   ```json
   {
     "username": "newuser",
     "password": "ValidPass123!",
     "roleId": 2,  // Must be 1 or 2
     "isActive": true
   }
   ```

3. **Run Migrations**
   ```bash
   # If roles table is empty
   dotnet ef database update --project SuperMarketPOS.Infrastructure --startup-project SuperMarketPOS.Api
   ```

### Issue 5: Password Validation Failures

**Symptoms**:
```json
{
  "errors": {
    "Password": [
      "Password must contain at least one uppercase letter",
      "Password must contain at least one special character"
    ]
  }
}
```

**Solutions**:

1. **Check Password Requirements**
   - ? Minimum 8 characters
   - ? At least one uppercase (A-Z)
   - ? At least one lowercase (a-z)
   - ? At least one digit (0-9)
   - ? At least one special character (!@#$%^&*)

2. **Valid Password Examples**
   ```
   ? "Password123!"
   ? "SecureP@ss1"
   ? "MyPass#2024"
   ? "password123" (no uppercase, no special)
   ? "PASSWORD!" (no lowercase, no digit)
   ```

### Issue 6: Database Connection Errors

**Symptoms**:
```json
{
  "status": 500,
  "title": "Internal Server Error"
}
```

**Solutions**:

1. **Check Connection String**
   ```json
   // appsettings.json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=supermarketpos;Username=postgres;Password=yourpassword"
     }
   }
   ```

2. **Test Database Connection**
   ```bash
   psql -h localhost -U postgres -d supermarketpos
   ```

3. **Check Database Logs**
   ```bash
   # Check Serilog output
   tail -f Logs/supermarketpos-<date>.log
   ```

4. **Verify Tables Exist**
   ```sql
   \dt  -- List all tables
   -- Should show: roles, users, auth_refresh_tokens
   ```

### Issue 7: Swagger "Authorize" Not Working

**Symptoms**:
- Enter token in Swagger
- Still get 401 Unauthorized

**Solutions**:

1. **Correct Token Format**
   ```
   ? Wrong: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
   ? Correct: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
   ```

2. **Get Fresh Token**
   - Use `/api/auth/login` endpoint in Swagger
   - Copy `accessToken` from response
   - Click "Authorize" ? Enter `Bearer <accessToken>`

3. **Check Token Expiration**
   - Tokens expire after 60 minutes
   - Decode at jwt.io and check `exp` claim

---

## Related Documentation

- **[User Management System](./User-Management.md)** - Complete user management API reference
- **[JWT Authentication Service](./JWT-Authentication-Service.md)** - JWT token generation and validation
- **[Exception Handling](./Exception-Handling.md)** - Global error handling and ProblemDetails
- **[Serilog Logging](./Serilog-Logging.md)** - Structured logging configuration

---

## Summary

The Admin Creation Process provides a secure, validated, and well-architected solution for managing user accounts:

### ? Key Features
- **Role-Based Authorization**: Only Admin users can create other users
- **Password Security**: PBKDF2 hashing with salt and 100,000 iterations
- **Comprehensive Validation**: FluentValidation + business rule checks
- **Database Integrity**: Foreign key constraints and unique indexes
- **Audit Logging**: All operations logged with Serilog
- **Error Handling**: RFC 7807 ProblemDetails responses

### ?? Security Highlights
- JWT tokens include role claims for authorization
- Passwords never logged or stored in plain text
- Username uniqueness enforced at DB and app levels
- Role validation prevents orphaned user records
- Comprehensive input validation prevents injection attacks

### ?? Performance Considerations
- Database indexes on `username` and `role_id` for fast lookups
- AsNoTracking for read-only queries
- Async/await throughout for scalability
- Connection pooling via Entity Framework Core

### ?? Best Practices Implemented
- Clean Architecture separation
- Dependency Injection
- SOLID principles
- Repository pattern
- DTOs for data transfer
- Comprehensive logging
- Standardized error handling

---

**Last Updated**: January 2024  
**Version**: 1.0  
**API Version**: v1
