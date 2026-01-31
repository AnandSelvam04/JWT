# User Management System

## Overview

The User Management System provides comprehensive functionality for administrators to manage user accounts in the SuperMarketPOS application. This includes creating users, changing passwords, and managing user status, all protected by role-based authorization.

---

## Table of Contents

1. [Features](#features)
2. [Architecture](#architecture)
3. [Database Schema](#database-schema)
4. [API Endpoints](#api-endpoints)
5. [Role-Based Authorization](#role-based-authorization)
6. [DTOs and Validation](#dtos-and-validation)
7. [Security Features](#security-features)
8. [Usage Examples](#usage-examples)
9. [Error Handling](#error-handling)

---

## Features

### Administrator Capabilities
- ? Create new users with specified roles
- ? Change user passwords
- ? Update user information (username, role, status)
- ? Activate/deactivate user accounts
- ? Delete users
- ? View all users
- ? View individual user details

### Security Features
- ?? Role-based authorization (Admin only)
- ?? Password complexity requirements
- ?? Automatic token revocation on password change
- ?? Username uniqueness validation
- ?? Role existence validation

---

## Architecture

The implementation follows Clean Architecture principles:

### Layer Structure

```
SuperMarketPOS.Api (Presentation)
??? Controllers/AdminController.cs
??? Authorization/AuthorizeRolesAttribute.cs
??? Extensions/ServiceRegisterExtension.cs

SuperMarketPOS.Core (Domain)
??? Interfaces/IUserManagementService.cs
??? DTOs/User/
?   ??? CreateUserRequest.cs
?   ??? UpdateUserRequest.cs
?   ??? ChangePasswordRequest.cs
?   ??? UserResponse.cs
??? Validators/User/
?   ??? CreateUserRequestValidator.cs
?   ??? UpdateUserRequestValidator.cs
?   ??? ChangePasswordRequestValidator.cs
??? Constants/Roles.cs
??? Exceptions/
    ??? NotFoundException.cs
    ??? ValidationProblemException.cs

SuperMarketPOS.Infrastructure (Infrastructure)
??? Services/UserManagementService.cs

SuperMarketPOS.Model (Data)
??? Auth/Role.cs
```

---

## Database Schema

### Roles Table
```sql
CREATE TABLE roles (
    role_id SERIAL PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE
);

-- Seed Data
INSERT INTO roles (role_id, role_name) VALUES (1, 'Admin');
INSERT INTO roles (role_id, role_name) VALUES (2, 'Cashier');
```

### Users Table
```sql
CREATE TABLE users (
    user_id SERIAL PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    role_id INTEGER NOT NULL REFERENCES roles(role_id),
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);
```

### Roles Reference
| Role ID | Role Name | Permissions |
|---------|-----------|-------------|
| 1       | Admin     | Full access: User management, all operations |
| 2       | Cashier   | Limited access: POS operations only |

---

## API Endpoints

Base URL: `/api/admin`

All endpoints require authentication and Admin role.

### 1. Create User
**POST** `/api/admin/users`

Creates a new user account.

**Request Body:**
```json
{
  "username": "john.doe",
  "password": "SecurePass123!",
  "roleId": 2,
  "isActive": true
}
```

**Response (201 Created):**
```json
{
  "userId": 5,
  "username": "john.doe",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Validation Rules:**
- Username: 3-50 characters, alphanumeric and `._@-`
- Password: 8-100 characters, must include uppercase, lowercase, digit, and special character
- RoleId: Must exist in roles table
- Username must be unique

---

### 2. Change User Password
**PUT** `/api/admin/users/{id}/password`

Changes a user's password and revokes all their refresh tokens.

**Request Body:**
```json
{
  "userId": 5,
  "newPassword": "NewSecurePass456!"
}
```

**Response (200 OK):**
```json
{
  "message": "Password changed successfully. All refresh tokens have been revoked."
}
```

**Side Effects:**
- Password is hashed using ASP.NET Core Identity's PasswordHasher
- All user's refresh tokens are revoked for security

---

### 3. Get All Users
**GET** `/api/admin/users`

Retrieves a list of all users with their role information.

**Response (200 OK):**
```json
[
  {
    "userId": 1,
    "username": "admin",
    "roleId": 1,
    "roleName": "Admin",
    "isActive": true,
    "createdAt": "2024-01-01T00:00:00Z"
  },
  {
    "userId": 5,
    "username": "john.doe",
    "roleId": 2,
    "roleName": "Cashier",
    "isActive": true,
    "createdAt": "2024-01-15T10:30:00Z"
  }
]
```

---

### 4. Get User by ID
**GET** `/api/admin/users/{id}`

Retrieves detailed information about a specific user.

**Response (200 OK):**
```json
{
  "userId": 5,
  "username": "john.doe",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-15T10:30:00Z"
}
```

---

### 5. Update User
**PUT** `/api/admin/users/{id}`

Updates user information (username, role, or active status).

**Request Body:**
```json
{
  "userId": 5,
  "username": "jane.doe",
  "roleId": 1,
  "isActive": true
}
```

**Response (200 OK):**
```json
{
  "userId": 5,
  "username": "jane.doe",
  "roleId": 1,
  "roleName": "Admin",
  "isActive": true,
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Notes:**
- All fields are optional (partial update)
- Username uniqueness is validated
- Role existence is validated

---

### 6. Activate User
**PUT** `/api/admin/users/{id}/activate`

Activates a deactivated user account.

**Response (200 OK):**
```json
{
  "message": "User activated successfully"
}
```

---

### 7. Deactivate User
**PUT** `/api/admin/users/{id}/deactivate`

Deactivates a user account and revokes all their refresh tokens.

**Response (200 OK):**
```json
{
  "message": "User deactivated successfully. All refresh tokens have been revoked."
}
```

**Side Effects:**
- User cannot log in until reactivated
- All refresh tokens are revoked

---

### 8. Delete User
**DELETE** `/api/admin/users/{id}`

Permanently deletes a user and all associated refresh tokens.

**Response (204 No Content)**

**Warning:** This operation is irreversible. Consider deactivation instead.

---

## Role-Based Authorization

### Implementation

The system uses custom role-based authorization with JWT claims:

#### 1. Roles Constants
```csharp
public static class Roles
{
    public const string Admin = "1";    // Database role_id
    public const string Cashier = "2";  // Database role_id
}
```

#### 2. Custom Authorization Attribute
```csharp
public class AuthorizeRolesAttribute : AuthorizeAttribute
{
    public AuthorizeRolesAttribute(params string[] roles)
    {
        Roles = string.Join(",", roles);
    }
}
```

#### 3. Controller Protection
```csharp
[Authorize]
[AuthorizeRoles(Roles.Admin)]
public class AdminController : ControllerBase
{
    // All endpoints require Admin role
}
```

### JWT Claims

When a user logs in, the following claims are included in the JWT:

```json
{
  "sub": "5",                          // User ID
  "name": "john.doe",                  // Username
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "2",  // Role ID
  "jti": "unique-token-id",
  "exp": 1705321800,
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers"
}
```

### Authorization Flow

1. User logs in with credentials
2. `AuthService` validates user and generates JWT with role claim
3. Client includes JWT in Authorization header: `Bearer <token>`
4. ASP.NET Core validates JWT signature and expiration
5. `AuthorizeRoles` attribute checks if user's role matches required role(s)
6. If authorized, request proceeds; otherwise, 403 Forbidden

---

## DTOs and Validation

### CreateUserRequest

**Properties:**
- `Username` (string, required): 3-50 chars, alphanumeric + `._@-`
- `Password` (string, required): 8-100 chars, complexity requirements
- `RoleId` (int, required): Must exist in database
- `IsActive` (bool, required): Default true

**Password Requirements:**
- Minimum 8 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one digit
- At least one special character

---

### ChangePasswordRequest

**Properties:**
- `UserId` (int, required): Must be > 0
- `NewPassword` (string, required): Same complexity as CreateUser

---

### UpdateUserRequest

**Properties:**
- `UserId` (int, required): Must be > 0
- `Username` (string, optional): If provided, 3-50 chars, alphanumeric + `._@-`
- `RoleId` (int?, optional): If provided, must exist in database
- `IsActive` (bool?, optional): true/false

**Validation Logic:**
- All fields except UserId are optional (partial update)
- If Username provided, must be unique and valid format
- If RoleId provided, must exist in roles table

---

### UserResponse

**Properties:**
- `UserId` (int): User's ID
- `Username` (string): User's username
- `RoleId` (int): User's role ID
- `RoleName` (string): User's role name (joined from roles table)
- `IsActive` (bool): User's active status
- `CreatedAt` (DateTime): Account creation timestamp

---

## Security Features

### 1. Password Hashing
- Uses ASP.NET Core Identity's `PasswordHasher<User>`
- PBKDF2-based hashing with salt
- Secure against rainbow table attacks

```csharp
user.PasswordHash = _hasher.HashPassword(user, request.Password);
```

### 2. Token Revocation on Critical Actions

**Automatic token revocation occurs when:**
- Password is changed
- User is deactivated

This ensures compromised sessions are immediately invalidated.

### 3. Username Uniqueness
- Database constraint ensures uniqueness
- Service layer validates before creation/update
- Returns clear error messages

### 4. Role Validation
- Validates role exists before user creation/update
- Prevents orphaned user records
- Maintains referential integrity

### 5. Authorization Hierarchy
- Only Admin role can access user management endpoints
- Cashiers cannot manage users
- Separation of concerns

---

## Usage Examples

### Example 1: Create a New Cashier User

**Request:**
```bash
curl -X POST https://localhost:7001/api/admin/users \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "cashier01",
    "password": "Cashier123!",
    "roleId": 2,
    "isActive": true
  }'
```

**Response:**
```json
{
  "userId": 10,
  "username": "cashier01",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-20T14:30:00Z"
}
```

---

### Example 2: Change Password for Security Breach

**Request:**
```bash
curl -X PUT https://localhost:7001/api/admin/users/10/password \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": 10,
    "newPassword": "NewSecure456!"
  }'
```

**Response:**
```json
{
  "message": "Password changed successfully. All refresh tokens have been revoked."
}
```

**Effect:** User must log in again with the new password.

---

### Example 3: Temporarily Disable a User

**Request:**
```bash
curl -X PUT https://localhost:7001/api/admin/users/10/deactivate \
  -H "Authorization: Bearer <admin_jwt_token>"
```

**Response:**
```json
{
  "message": "User deactivated successfully. All refresh tokens have been revoked."
}
```

**Effect:** User cannot log in until reactivated.

---

### Example 4: Promote Cashier to Admin

**Request:**
```bash
curl -X PUT https://localhost:7001/api/admin/users/10 \
  -H "Authorization: Bearer <admin_jwt_token>" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": 10,
    "roleId": 1
  }'
```

**Response:**
```json
{
  "userId": 10,
  "username": "cashier01",
  "roleId": 1,
  "roleName": "Admin",
  "isActive": true,
  "createdAt": "2024-01-20T14:30:00Z"
}
```

---

## Error Handling

The system uses the global exception handling middleware with RFC 7807 ProblemDetails.

### Common Error Responses

#### 400 Bad Request - Validation Error
```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/admin/users",
  "errors": {
    "Username": ["Username is already taken"],
    "Password": ["Password must contain at least one uppercase letter"]
  }
}
```

#### 401 Unauthorized - Not Authenticated
```json
{
  "type": "https://httpstatuses.com/401",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Authentication required. Please provide a valid JWT token.",
  "instance": "/api/admin/users"
}
```

#### 403 Forbidden - Not Admin Role
```json
{
  "type": "https://httpstatuses.com/403",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have permission to access this resource. Admin role required.",
  "instance": "/api/admin/users"
}
```

#### 404 Not Found - User or Role Not Found
```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Not Found",
  "status": 404,
  "detail": "User with ID '999' was not found.",
  "instance": "/api/admin/users/999"
}
```

#### 500 Internal Server Error
```json
{
  "type": "https://httpstatuses.com/500",
  "title": "Internal Server Error",
  "status": 500,
  "detail": "An unexpected error occurred while processing your request.",
  "instance": "/api/admin/users"
}
```

---

## Service Registration

Services are registered in `ServiceRegisterExtension.cs`:

```csharp
public static IServiceCollection AddApplicationServices(this IServiceCollection services)
{
    // User management services
    services.AddScoped<IUserManagementService, UserManagementService>();
    services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
    services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
    services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();

    return services;
}
```

---

## Logging

The system uses Serilog for comprehensive logging:

### Log Examples

**User Creation:**
```log
[INF] Admin creating user: cashier01 with role: 2
[INF] User created successfully: 10 - cashier01
```

**Password Change:**
```log
[INF] Admin changing password for user: 10
[INF] Password changed successfully for user: 10. All refresh tokens revoked.
```

**Validation Failure:**
```log
[WRN] Username cashier01 already exists
```

**User Not Found:**
```log
[WRN] User 999 not found
```

---

## Best Practices

### 1. Use Deactivation Over Deletion
Prefer deactivating users instead of deleting them to maintain audit trails and referential integrity.

### 2. Regular Password Changes
Implement a policy for periodic password changes, especially for admin accounts.

### 3. Monitor Admin Actions
All admin actions are logged with Serilog. Review logs regularly for audit purposes.

### 4. Role Segregation
- Admin: Full system access, user management
- Cashier: POS operations only

### 5. Token Security
- Access tokens expire in 60 minutes (configurable)
- Refresh tokens expire in 7 days
- Tokens are revoked on password change/deactivation

---

## Related Documentation

- [JWT Authentication Service](./JWT-Authentication-Service.md)
- [Exception Handling](./Exception-Handling.md)
- [Serilog Logging](./Serilog-Logging.md)

---

## Summary

The User Management System provides a comprehensive, secure solution for managing user accounts with:
- ? Role-based authorization (Admin only)
- ? Comprehensive CRUD operations
- ? Password security with complexity requirements
- ? Automatic token revocation on critical actions
- ? Full validation and error handling
- ? Audit logging with Serilog
- ? Clean Architecture implementation

All endpoints are protected by JWT authentication and Admin role authorization, ensuring only authorized administrators can manage user accounts.
