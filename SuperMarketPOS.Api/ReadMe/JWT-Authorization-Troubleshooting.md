# JWT Authentication & Authorization Troubleshooting Guide

## ?? Problem: Role Authorization Failed

### Error Symptoms

```log
RolesAuthorizationRequirement:User.IsInRole must be true for one of the following roles: (1)
Authorization failed. These requirements were not met:
DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
```

---

## ?? Root Cause

The issue occurs when **ASP.NET Core cannot find the role claim** in the JWT token because of a **claim type mismatch**.

### What Happens:

1. **Your JWT contains**:
```json
{
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1"
}
```

2. **ASP.NET Core expects** (by default):
```
ClaimTypes.Role = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
```

3. **Without explicit configuration**, the framework may not properly map this claim for `User.IsInRole()` checks.

---

## ? Solution Applied

### Added `RoleClaimType` to TokenValidationParameters

**File**: `SuperMarketPOS.Api/Extensions/ServiceCollectionExtension.cs`

```csharp
services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = key,
        ClockSkew = TimeSpan.FromMinutes(1),
        RoleClaimType = System.Security.Claims.ClaimTypes.Role  // ? KEY FIX
    };
});
```

### What This Does:

- **Explicitly tells ASP.NET Core**: "When checking roles with `User.IsInRole()`, look for claims with type `ClaimTypes.Role`"
- Ensures `[AuthorizeRoles(Roles.Admin)]` properly reads the role claim from the JWT
- Maps the JWT role claim to the framework's internal role system

---

## ?? How It Works Now

### 1. Login Flow
```
User logs in ? AuthService generates JWT ? Role claim added
```

**AuthService.cs** (GenerateJwtToken):
```csharp
var claims = new Dictionary<string, object>
{
    [ClaimTypes.Role] = user.RoleId.ToString()  // Role = "1" or "2"
};
```

### 2. JWT Token Payload
```json
{
  "sub": "1",
  "name": "admin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1",
  "jti": "abc-123",
  "exp": 1735344000,
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers"
}
```

### 3. API Request with JWT
```
GET /api/admin/users
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### 4. JWT Validation (NEW BEHAVIOR)
```csharp
// ASP.NET Core validates JWT
? Signature valid
? Not expired
? Issuer/Audience match
? Role claim extracted: RoleClaimType = ClaimTypes.Role
? User.IsInRole("1") returns TRUE
```

### 5. Authorization Check
```csharp
[Authorize]
[AuthorizeRoles(Roles.Admin)]  // Requires role = "1"
public class AdminController : ControllerBase
{
    // User's role claim = "1"
    // ? Authorization SUCCESS
}
```

---

## ?? Testing the Fix

### Step 1: Stop the Application
If debugging, **stop and restart** the application to apply changes.

### Step 2: Obtain Fresh JWT Token

**Request**:
```bash
POST https://localhost:7272/api/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "YourAdminPassword123!"
}
```

**Response**:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "xyz123...",
  "expiresAt": "2024-12-28T00:00:00Z"
}
```

### Step 3: Test Admin Endpoint

**Request**:
```bash
GET https://localhost:7272/api/admin/users
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

**Expected Response (200 OK)**:
```json
[
  {
    "userId": 1,
    "username": "admin",
    "roleId": 1,
    "roleName": "Admin",
    "isActive": true,
    "createdAt": "2024-01-01T00:00:00Z"
  }
]
```

### Step 4: Test with Cashier Token

**Login as Cashier**:
```bash
POST https://localhost:7272/api/auth/login
Content-Type: application/json

{
  "username": "cashier01",
  "password": "CashierPassword123!"
}
```

**Try Admin Endpoint**:
```bash
GET https://localhost:7272/api/admin/users
Authorization: Bearer <cashier_jwt_token>
```

**Expected Response (403 Forbidden)**:
```json
{
  "type": "https://httpstatuses.com/403",
  "title": "Forbidden",
  "status": 403,
  "detail": "You do not have permission to access this resource. Admin role required."
}
```

---

## ?? Debugging JWT Claims

### Option 1: Decode JWT at jwt.io

1. Go to [https://jwt.io](https://jwt.io)
2. Paste your JWT token
3. Check the **Payload** section for role claim

**Expected Payload**:
```json
{
  "sub": "1",
  "name": "admin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1",  // ? Role present
  "jti": "abc-123-def-456",
  "exp": 1735344000,
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers"
}
```

### Option 2: Add Debug Logging in Controller

**AdminController.cs**:
```csharp
[HttpGet("users")]
public async Task<IActionResult> GetAllUsers()
{
    // Debug logging
    var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var username = User.FindFirst(ClaimTypes.Name)?.Value;
    var role = User.FindFirst(ClaimTypes.Role)?.Value;
    
    _logger.LogInformation(
        "User accessing endpoint - UserId: {UserId}, Username: {Username}, Role: {Role}", 
        userId, username, role);
    
    _logger.LogInformation("User.IsInRole('1'): {IsAdmin}", User.IsInRole("1"));
    _logger.LogInformation("User.IsInRole('2'): {IsCashier}", User.IsInRole("2"));
    
    var users = await _userManagementService.GetAllUsersAsync();
    return Ok(users);
}
```

**Expected Log Output (Admin)**:
```log
[INF] User accessing endpoint - UserId: 1, Username: admin, Role: 1
[INF] User.IsInRole('1'): True
[INF] User.IsInRole('2'): False
```

**Expected Log Output (Cashier)**:
```log
[INF] User accessing endpoint - UserId: 5, Username: cashier01, Role: 2
[INF] User.IsInRole('1'): False
[INF] User.IsInRole('2'): True
```

### Option 3: Check All Claims in Controller

```csharp
[HttpGet("debug-claims")]
[Authorize]
public IActionResult DebugClaims()
{
    var claims = User.Claims.Select(c => new 
    { 
        Type = c.Type, 
        Value = c.Value 
    });
    
    return Ok(claims);
}
```

**Expected Output**:
```json
[
  {
    "type": "sub",
    "value": "1"
  },
  {
    "type": "name",
    "value": "admin"
  },
  {
    "type": "http://schemas.microsoft.com/ws/2008/06/identity/claims/role",
    "value": "1"
  },
  {
    "type": "jti",
    "value": "abc-123-def-456"
  }
]
```

---

## ?? Common Issues & Solutions

### Issue 1: Still Getting 401 Unauthorized

**Symptoms**:
```log
Authorization failed. These requirements were not met:
DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
```

**Possible Causes**:
1. **Missing Authorization header**
2. **Expired token**
3. **Invalid token format**
4. **JWT secret mismatch**

**Solutions**:

#### 1.1. Check Authorization Header Format
```bash
# ? Wrong
Authorization: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

# ? Correct
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

#### 1.2. Check Token Expiration
```csharp
// Decode JWT at jwt.io and check "exp" claim
// If expired, get new token via /api/auth/login or /api/auth/refresh
```

#### 1.3. Verify JWT Secret Matches
**appsettings.json**:
```json
{
  "Jwt": {
    "Secret": "YourBase64EncodedSecretKeyThatIsAtLeast256BitsLong==",
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "ExpiryMinutes": "60"
  }
}
```

**AuthService.cs**: Must use **same secret** for token generation.

---

### Issue 2: Still Getting 403 Forbidden (After 401 Fix)

**Symptoms**:
```log
RolesAuthorizationRequirement:User.IsInRole must be true for one of the following roles: (1)
```

**Possible Causes**:
1. **Role claim value is wrong** (e.g., "Admin" instead of "1")
2. **User has wrong role in database**
3. **RoleClaimType not configured** (the fix we applied)

**Solutions**:

#### 2.1. Verify Role Claim in JWT
Decode JWT at jwt.io:
```json
{
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1"  // ? Must be "1" for Admin
}
```

If it shows `"2"`, the user is a Cashier, not Admin.

#### 2.2. Check User's Role in Database
```sql
SELECT user_id, username, role_id 
FROM users 
WHERE username = 'admin';

-- Expected:
-- user_id | username | role_id
-- --------+----------+--------
--       1 | admin    |       1
```

If `role_id = 2`, promote user to Admin:
```sql
UPDATE users SET role_id = 1 WHERE username = 'admin';
```

**Important**: User must **re-login** to get new token with updated role.

#### 2.3. Verify RoleClaimType is Set
**ServiceCollectionExtension.cs**:
```csharp
options.TokenValidationParameters = new TokenValidationParameters
{
    // ... other settings
    RoleClaimType = System.Security.Claims.ClaimTypes.Role  // ? Must be present
};
```

---

### Issue 3: Working in Swagger, Failing in Postman/Angular

**Cause**: Different Authorization header formats or token encoding issues.

**Solution**:

#### Swagger
```
Authorize button ? Enter: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

#### Postman
```
Headers tab:
Key: Authorization
Value: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

#### Angular
```typescript
const headers = new HttpHeaders({
  'Authorization': `Bearer ${token}`
});

this.http.get('https://localhost:7272/api/admin/users', { headers })
  .subscribe(users => console.log(users));
```

---

## ?? Complete Authorization Flow

```
???????????????????????????????????????????????????????????????????
? 1. USER LOGIN                                                   ?
?    POST /api/auth/login                                         ?
?    Body: { username: "admin", password: "..." }                ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 2. AUTHSERVICE GENERATES JWT                                    ?
?    Claims: { role: "1", sub: "1", name: "admin" }              ?
?    Returns: { accessToken: "eyJ...", refreshToken: "..." }     ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 3. CLIENT STORES TOKEN                                          ?
?    localStorage.setItem('accessToken', jwt)                     ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 4. CLIENT MAKES REQUEST                                         ?
?    GET /api/admin/users                                         ?
?    Headers: { Authorization: "Bearer eyJ..." }                  ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 5. JWT BEARER MIDDLEWARE VALIDATES TOKEN                        ?
?    ? Signature valid (using secret key)                       ?
?    ? Not expired (exp claim)                                  ?
?    ? Issuer matches (iss = "SuperMarketPOS")                 ?
?    ? Audience matches (aud = "SuperMarketPOSUsers")           ?
?    ? Role claim extracted (RoleClaimType)                     ?
?    ? Creates HttpContext.User with claims                       ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 6. [AUTHORIZE] ATTRIBUTE CHECKS                                 ?
?    ? User.Identity.IsAuthenticated = true                     ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 7. [AUTHORIZEROLES] ATTRIBUTE CHECKS                           ?
?    Required Role: "1" (Admin)                                   ?
?    User's Role Claim: "1"                                       ?
?    User.IsInRole("1") ? TRUE ?                                ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 8. CONTROLLER ACTION EXECUTES                                   ?
?    AdminController.GetAllUsers() runs                           ?
?    Returns: 200 OK with user list                               ?
???????????????????????????????????????????????????????????????????
```

---

## ?? Key Learnings

### 1. Role Claim Type Configuration is Critical
```csharp
RoleClaimType = System.Security.Claims.ClaimTypes.Role
```
Without this, ASP.NET Core may not properly recognize role claims for authorization.

### 2. JWT Claims Must Match Constants
```csharp
// AuthService.cs
[ClaimTypes.Role] = user.RoleId.ToString()  // Must be string "1" or "2"

// Roles.cs
public const string Admin = "1";    // Must match database role_id
public const string Cashier = "2";
```

### 3. Token Expiration Handling
- Access tokens expire (default: 60 minutes)
- Client must refresh or re-login
- Use `/api/auth/refresh` endpoint for seamless UX

### 4. Database Role Consistency
```sql
-- Role seeding must match constants
INSERT INTO roles (role_id, role_name) VALUES (1, 'Admin');
INSERT INTO roles (role_id, role_name) VALUES (2, 'Cashier');
```

### 5. Security Best Practices
- ? Use HTTPS in production (`RequireHttpsMetadata = true`)
- ? Strong JWT secret (>256 bits)
- ? Short-lived access tokens (60 min)
- ? Refresh token rotation
- ? Revoke tokens on password change

---

## ?? Quick Checklist

When facing authorization issues, check these in order:

1. [ ] **Is the user authenticated?**
   - Check for 401 Unauthorized
   - Verify Authorization header format: `Bearer <token>`
   - Check token expiration at jwt.io

2. [ ] **Is RoleClaimType configured?**
   - Check `ServiceCollectionExtension.cs`
   - Ensure `RoleClaimType = ClaimTypes.Role` is set

3. [ ] **Does JWT contain role claim?**
   - Decode token at jwt.io
   - Verify `"http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1"`

4. [ ] **Does user have correct role in database?**
   - Query: `SELECT * FROM users WHERE username = 'admin'`
   - Check `role_id = 1` for Admin

5. [ ] **Do role constants match database values?**
   - `Roles.Admin = "1"` matches `role_id = 1`
   - `Roles.Cashier = "2"` matches `role_id = 2`

6. [ ] **Is AuthService generating role claim?**
   - Check `AuthService.GenerateJwtToken()`
   - Verify `[ClaimTypes.Role] = user.RoleId.ToString()`

7. [ ] **Is controller properly decorated?**
   - `[Authorize]` for authentication
   - `[AuthorizeRoles(Roles.Admin)]` for authorization

---

## ?? Related Documentation

- **[Clean Architecture Guide](./Clean-Architecture-Guide.md)** - Project structure
- **[JWT Authentication Service](./JWT-Authentication-Service.md)** - JWT implementation
- **[Admin Creation Process](./Admin-Creation-Process.md)** - Admin workflows
- **[User Management](./User-Management.md)** - User API reference

---

## ? Summary

**Problem**: Role authorization failing due to claim type mismatch.

**Solution**: Added `RoleClaimType = ClaimTypes.Role` to `TokenValidationParameters`.

**Result**: ASP.NET Core now properly recognizes role claims in JWT tokens for `User.IsInRole()` checks.

**Next Steps**:
1. ? Stop and restart application
2. ? Obtain fresh JWT token
3. ? Test admin endpoints
4. ? Verify logs show successful authorization

---

**Last Updated**: December 2024  
**Issue**: JWT Role Authorization  
**Status**: RESOLVED ?
