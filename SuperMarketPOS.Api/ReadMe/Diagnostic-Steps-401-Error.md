# Immediate Diagnostic Steps for 401 Error

## ?? Current Status
You're getting 401 Unauthorized even after following Swagger authentication steps.

## ?? Step-by-Step Diagnostic

### Step 1: Verify You Have Users in Database

Run this in PostgreSQL:

```sql
SELECT user_id, username, role_id, is_active FROM users;
```

**Expected Output**:
```
 user_id | username  | role_id | is_active
---------+-----------+---------+-----------
       1 | admin     |       1 | t
```

**If empty**, you need to create a test admin user first. Follow Step 1A below.

### Step 1A: Create Test Admin User (If Database is Empty)

Since you can't use the API to create users without logging in first, you need to manually insert one admin user:

```sql
-- First, ensure roles exist
INSERT INTO roles (role_id, role_name) VALUES (1, 'Admin') ON CONFLICT DO NOTHING;
INSERT INTO roles (role_id, role_name) VALUES (2, 'Cashier') ON CONFLICT DO NOTHING;

-- Create a test admin user with a known password
-- This uses a pre-generated hash for password: "Admin123!"
INSERT INTO users (username, password_hash, role_id, is_active, created_at)
VALUES (
    'testadmin',
    'AQAAAAIAAYagAAAAEGQ5xL7vQZP9vF8Kj2L4M6N8P0R2T4V6X8Z0B2D4F6H8J0L2N4',
    1,
    true,
    CURRENT_TIMESTAMP
);
```

**?? Important**: The password hash above is a placeholder. You need to generate a real hash. 

**Better approach**: Let me create a SQL script that generates a proper hash.

Actually, let's use a simpler approach - I'll create a console app snippet that you can run once to generate the hash:

```csharp
// Run this in a C# script or console app
using Microsoft.AspNetCore.Identity;

class Program
{
    static void Main()
    {
        var hasher = new PasswordHasher<object>();
        string password = "Admin123!";
        string hash = hasher.HashPassword(null, password);
        Console.WriteLine($"Password: {password}");
        Console.WriteLine($"Hash: {hash}");
    }
}
```

---

### Step 2: Restart Application

**Critical**: Stop and restart your application after making the configuration changes.

1. Press **Shift+F5** to stop debugging
2. Press **F5** to start again

---

### Step 3: Test Login with Detailed Logging

#### A. Open Swagger UI

Navigate to: `https://localhost:7272/swagger`

#### B. Login

1. Find `POST /api/Auth/login`
2. Click "Try it out"
3. Enter credentials:
```json
{
  "username": "testadmin",
  "password": "Admin123!"
}
```
4. Click "Execute"

#### C. Check Response

**Success Response** (200 OK):
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64string...",
  "expiresAt": "2026-01-01T20:09:52.000Z"
}
```

**If you get 401 here**, check:
- Username/password correct?
- User exists in database?
- User `is_active = true`?

#### D. Decode the JWT Token

1. Copy the `accessToken`
2. Go to [https://jwt.io](https://jwt.io)
3. Paste token in "Encoded" section
4. Check the **Payload**:

**Expected Payload**:
```json
{
  "sub": "1",
  "name": "testadmin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "1",
  "jti": "unique-guid",
  "exp": 1735761592,
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers"
}
```

**Critical Check**: Is the `role` claim present and = "1"?

---

### Step 4: Authorize in Swagger

1. Click the **"Authorize"** button (?? lock icon at top right)
2. In the popup, enter:
```
Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```
(Replace with your actual token - must include "Bearer " prefix)

3. Click "Authorize"
4. Click "Close"

**Visual Check**: The lock icon should now be **closed** (??)

---

### Step 5: Test Admin Endpoint with Debug Logging

1. Find `GET /api/Admin/users`
2. Click "Try it out"
3. Click "Execute"

#### A. Check Response

**Success (200 OK)**:
```json
[
  {
    "userId": 1,
    "username": "testadmin",
    "roleId": 1,
    "roleName": "Admin",
    "isActive": true,
    "createdAt": "2026-01-01T00:00:00Z"
  }
]
```

**Still 401 Unauthorized?** ? Go to Step 6

---

### Step 6: Check Debug Logs

Open your log file: `SuperMarketPOS.Api/Logs/supermarketpos-<date>.log`

Look for the DEBUG section I added. You should see:

```log
[INF] === DEBUG: GetAllUsers called ===
[INF] User.Identity.IsAuthenticated: True
[INF] User.Identity.Name: testadmin
[INF] Claim - Type: sub, Value: 1
[INF] Claim - Type: name, Value: testadmin
[INF] Claim - Type: http://schemas.microsoft.com/ws/2008/06/identity/claims/role, Value: 1
[INF] Claim - Type: jti, Value: abc-123-def-456
[INF] Role Claim Type: http://schemas.microsoft.com/ws/2008/06/identity/claims/role
[INF] Role Claim Value: 1
[INF] User.IsInRole('1'): True
[INF] User.IsInRole('Admin'): False
```

**Key Checks**:
1. `User.Identity.IsAuthenticated` = **True**?
2. `Role Claim Value` = **"1"**?
3. `User.IsInRole('1')` = **True**?

---

### Step 7: Analyze the Problem

#### Scenario A: No Debug Logs Appear

**Meaning**: Request is being rejected BEFORE reaching the controller.

**Causes**:
1. ? Token not being sent
2. ? Token format wrong ("Bearer" prefix missing)
3. ? Token expired
4. ? Token signature invalid (secret mismatch)

**Solutions**:
- Check browser DevTools ? Network ? Request Headers
- Verify Authorization header is present: `Authorization: Bearer <token>`
- Re-authorize in Swagger (click Authorize button again)
- Get fresh token (login again)

#### Scenario B: Debug Logs Show `IsAuthenticated: False`

**Meaning**: Token validation failed.

**Causes**:
1. ? JWT secret mismatch between token generation and validation
2. ? Issuer/Audience mismatch
3. ? Token expired

**Solutions**:

1. **Verify JWT Configuration Match**:

**AuthService.cs** should use:
```csharp
string issuer = _config["Jwt:Issuer"] ?? "SuperMarketPOS";
string audience = _config["Jwt:Audience"] ?? "SuperMarketPOSUsers";
string secret = _config["Jwt:Secret"] ?? _config["Jwt:Key"];
```

**ServiceCollectionExtension.cs** should use:
```csharp
var issuer = jwtSection["Issuer"] ?? "SuperMarketPOS";
var audience = jwtSection["Audience"] ?? issuer;  // ?? This might be wrong!
var secretRaw = jwtSection["Key"] ?? jwtSection["Secret"];
```

**FOUND THE BUG!** Look at line 21 in `ServiceCollectionExtension.cs`:
```csharp
var audience = jwtSection["Audience"] ?? issuer;  // Falls back to issuer
```

But in `AuthService.cs` line 77:
```csharp
string audience = _config["Jwt:Audience"] ?? "SuperMarketPOSUsers";  // Falls back to "SuperMarketPOSUsers"
```

**If `appsettings.json` has `Audience: "SuperMarketPOSUsers"`**, this should work. But if it's missing, there's a mismatch!

#### Scenario C: Debug Logs Show `IsAuthenticated: True` but `Role Claim Value: NULL`

**Meaning**: Token is valid but no role claim found.

**Cause**: Role claim not being added during token generation.

**Solution**: Verify `AuthService.cs` line 96:
```csharp
[ClaimTypes.Role] = user.RoleId.ToString(),
```

Check that `user.RoleId` is not null or 0.

#### Scenario D: Debug Logs Show `Role Claim Value: 1` but `User.IsInRole('1'): False`

**Meaning**: Role claim exists but authorization check fails.

**Cause**: `RoleClaimType` not configured properly.

**Solution**: Verify `ServiceCollectionExtension.cs` line 58:
```csharp
RoleClaimType = System.Security.Claims.ClaimTypes.Role
```

This should match the claim type used in `AuthService.cs`.

---

### Step 8: Verify appsettings.json

Ensure your `appsettings.json` has:

```json
{
  "Jwt": {
    "Key": "U3VwZXJNYXJrZXRQT1NfU2VjdXJlX0tleV8yMDI1X1NlY3VyZV9TaWduaW5nX0tleV8zMjBiaXRz",
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "ExpiryMinutes": 15
  }
}
```

**Check**:
- `Issuer` = "SuperMarketPOS" (matches both AuthService and ServiceCollectionExtension)
- `Audience` = "SuperMarketPOSUsers" (must be explicit, not relying on fallback)
- `Key` or `Secret` is present and >256 bits

---

### Step 9: Check Browser DevTools

1. Open DevTools (F12)
2. Go to **Network** tab
3. Find the request to `/api/Admin/users`
4. Check **Request Headers** section

**Look for**:
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

**If missing**:
- You didn't authorize in Swagger (lock icon still open ??)
- Re-click Authorize button and enter token again

**If present but still 401**:
- Token might be expired (check exp claim at jwt.io)
- Token signature might be invalid (secret mismatch)

---

### Step 10: Test with cURL (Outside Swagger)

Sometimes Swagger has caching issues. Test directly with cURL:

```bash
# 1. Login
curl -X POST https://localhost:7272/api/auth/login \
  -H "Content-Type: application/json" \
  -k \
  -d '{
    "username": "testadmin",
    "password": "Admin123!"
  }'

# Copy the accessToken from response

# 2. Test admin endpoint
curl -X GET https://localhost:7272/api/admin/users \
  -H "Authorization: Bearer <YOUR_TOKEN_HERE>" \
  -k
```

If this works but Swagger doesn't, it's a Swagger issue. Clear browser cache and try again.

---

## ?? Quick Fixes

### Fix 1: Audience Mismatch

**Update** `ServiceCollectionExtension.cs` line 21:

```csharp
// Before (potential issue)
var audience = jwtSection["Audience"] ?? issuer;

// After (explicit fallback)
var audience = jwtSection["Audience"] ?? "SuperMarketPOSUsers";
```

### Fix 2: Ensure Audience in appsettings.json

Make sure `appsettings.json` explicitly has:
```json
"Audience": "SuperMarketPOSUsers"
```

### Fix 3: Clear Swagger Authorization

In Swagger:
1. Click "Authorize"
2. Click "Logout"
3. Login again
4. Authorize again with new token

---

## ?? Expected vs Actual

### Expected Flow (Working):
```
1. Login ? 200 OK + JWT token
2. Decode token ? role claim = "1" ?
3. Authorize in Swagger ? Lock closed ??
4. GET /api/admin/users with Authorization header
5. Token validated ? IsAuthenticated = True ?
6. Role check ? User.IsInRole("1") = True ?
7. Response ? 200 OK with data
```

### Your Current Flow (Not Working):
```
1. Login ? ??? (need to verify)
2. Decode token ? ??? (need to check)
3. Authorize in Swagger ? ??? (lock closed?)
4. GET /api/admin/users
5. Result ? 401 Unauthorized
```

---

## ?? What to Do Now

1. **Stop your application** (Shift+F5)
2. **Verify you have a user** in database (Step 1)
3. **Restart application** (F5)
4. **Login via Swagger** (Step 3)
5. **Decode the JWT** at jwt.io (Step 3D)
6. **Authorize in Swagger** (Step 4)
7. **Test endpoint** (Step 5)
8. **Check logs** for DEBUG output (Step 6)
9. **Report back** with:
   - What you see in the logs
   - What jwt.io shows for your token
   - Whether the lock icon is closed in Swagger

---

## ?? Checklist Before Testing

- [ ] PostgreSQL database running
- [ ] At least one user exists in `users` table with `role_id = 1`
- [ ] User `is_active = true`
- [ ] Application restarted (stop and start, not just hot reload)
- [ ] `appsettings.json` has all JWT settings
- [ ] Swagger UI opens successfully at `https://localhost:7272/swagger`

---

**Next Steps**: Follow the diagnostic steps above and report back with:
1. What logs show after GET /api/admin/users
2. JWT token decoded payload
3. Whether login was successful (200 OK)
4. Whether Swagger lock icon is closed

This will help pinpoint the exact issue!
