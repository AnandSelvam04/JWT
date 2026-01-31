# Quick Start Guide - Testing SuperMarketPOS API

## ?? Current Issue: 401 Unauthorized

Your error logs show:
```
Authorization failed. These requirements were not met:
DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
```

**Problem**: You're calling protected endpoints without a JWT token.

**Solution**: Follow the steps below to properly authenticate and access protected endpoints.

---

## ?? Prerequisites

Before testing, ensure you have:

1. ? PostgreSQL database running
2. ? Database migrations applied
3. ? At least one user seeded in the database
4. ? API running on `https://localhost:7272`

---

## ??? Step 0: Database Setup

### Check if You Have Users

Run this SQL query in PostgreSQL:

```sql
-- Check users table
SELECT user_id, username, role_id, is_active 
FROM users;
```

**If the table is empty**, you need to create an admin user first.

### Option A: Create Admin User via SQL

```sql
-- Insert admin role (if not exists)
INSERT INTO roles (role_id, role_name) 
VALUES (1, 'Admin')
ON CONFLICT (role_id) DO NOTHING;

-- Insert cashier role (if not exists)
INSERT INTO roles (role_id, role_name) 
VALUES (2, 'Cashier')
ON CONFLICT (role_id) DO NOTHING;

-- Create admin user
-- Password: Admin123! (hashed using ASP.NET Core Identity PasswordHasher)
INSERT INTO users (username, password_hash, role_id, is_active, created_at)
VALUES (
    'admin',
    'AQAAAAIAAYagAAAAEGxB9pZXHZx0z8KJYG0JR3YC5pKMJ7QMZqF8wZ3J8A9xK5L2N4M6P8R0S2T4V6W8Y0',  -- Admin123!
    1,
    true,
    CURRENT_TIMESTAMP
);

-- Create cashier user
-- Password: Cashier123! (hashed)
INSERT INTO users (username, password_hash, role_id, is_active, created_at)
VALUES (
    'cashier01',
    'AQAAAAIAAYagAAAAEJp9XYZ1QWE3F5H7J9K1M3O5Q7S9U1W3Y5A7C9E1G3I5K7M9O1Q3S5U7W9Y1A3C5E7',  -- Cashier123!
    2,
    true,
    CURRENT_TIMESTAMP
);
```

**Note**: The password hashes above are examples. You'll need to generate real hashes using the API or a password hasher tool.

### Option B: Create Admin User via API (Recommended)

First, you need to manually insert one admin user using SQL, then use the API to create others.

**Better Approach**: Add a seed user in your `UserConfiguration.cs` or create a database seeding script.

---

## ?? Step 1: Login to Get JWT Token

### Using Swagger UI (Easiest)

1. **Navigate to Swagger**:
   ```
   https://localhost:7272/swagger
   ```

2. **Find the Login Endpoint**:
   - Expand `POST /api/Auth/login`
   - Click "Try it out"

3. **Enter Credentials**:
   ```json
   {
     "username": "admin",
     "password": "Admin123!"
   }
   ```

4. **Execute** and copy the `accessToken` from the response:
   ```json
   {
     "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
     "refreshToken": "xyz123...",
     "expiresAt": "2024-01-01T20:54:52Z"
   }
   ```

5. **Authorize in Swagger**:
   - Click the "Authorize" button (?? icon at the top)
   - Enter: `Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...`
   - Click "Authorize"
   - Click "Close"

Now all subsequent requests in Swagger will include the token!

### Using cURL

```bash
# 1. Login
curl -X POST https://localhost:7272/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "username": "admin",
    "password": "Admin123!"
  }'

# Response:
# {
#   "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
#   "refreshToken": "xyz123...",
#   "expiresAt": "2024-01-01T20:54:52Z"
# }

# 2. Copy the accessToken and use it in subsequent requests
export JWT_TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."

# 3. Call protected endpoint
curl -X GET https://localhost:7272/api/admin/users \
  -H "Authorization: Bearer $JWT_TOKEN"
```

### Using Postman

#### Setup Environment Variable

1. **Create Request**: `POST https://localhost:7272/api/auth/login`
2. **Headers**:
   - `Content-Type: application/json`
3. **Body** (raw JSON):
   ```json
   {
     "username": "admin",
     "password": "Admin123!"
   }
   ```
4. **Send Request**
5. **Save Token to Environment Variable**:
   - Go to **Tests** tab
   - Add this script:
     ```javascript
     var jsonData = pm.response.json();
     pm.environment.set("jwt_token", jsonData.accessToken);
     ```
   - Now the token is saved as `{{jwt_token}}`

#### Use Token in Requests

1. **Create Request**: `GET https://localhost:7272/api/admin/users`
2. **Headers**:
   - `Authorization: Bearer {{jwt_token}}`
3. **Send Request**

### Using Browser (Fetch API)

Open browser console on `https://localhost:7272/swagger` and run:

```javascript
// 1. Login
const loginResponse = await fetch('https://localhost:7272/api/auth/login', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json'
  },
  body: JSON.stringify({
    username: 'admin',
    password: 'Admin123!'
  })
});

const loginData = await loginResponse.json();
console.log('JWT Token:', loginData.accessToken);

// 2. Store token
const token = loginData.accessToken;

// 3. Call protected endpoint
const usersResponse = await fetch('https://localhost:7272/api/admin/users', {
  headers: {
    'Authorization': `Bearer ${token}`
  }
});

const users = await usersResponse.json();
console.log('Users:', users);
```

---

## ?? Step 2: Test Protected Endpoints

### Example 1: Get All Users (Admin Only)

**Request**:
```bash
GET https://localhost:7272/api/admin/users
Authorization: Bearer <your_jwt_token>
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
  },
  {
    "userId": 2,
    "username": "cashier01",
    "roleId": 2,
    "roleName": "Cashier",
    "isActive": true,
    "createdAt": "2024-01-01T00:00:00Z"
  }
]
```

### Example 2: Create New User (Admin Only)

**Request**:
```bash
POST https://localhost:7272/api/admin/users
Authorization: Bearer <your_jwt_token>
Content-Type: application/json

{
  "username": "cashier02",
  "password": "Cashier123!",
  "roleId": 2,
  "isActive": true
}
```

**Expected Response (201 Created)**:
```json
{
  "userId": 3,
  "username": "cashier02",
  "roleId": 2,
  "roleName": "Cashier",
  "isActive": true,
  "createdAt": "2024-01-01T19:55:00Z"
}
```

### Example 3: Test Cashier Access (Should Fail)

```bash
# 1. Login as cashier
POST https://localhost:7272/api/auth/login
{
  "username": "cashier01",
  "password": "Cashier123!"
}

# 2. Try to access admin endpoint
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

## ?? Debugging Your Current Error

Your logs show you're calling:
```
GET https://localhost:7272/api/Admin/users
```

**But there's NO Authorization header!**

### Check Your Request

#### In Swagger:
- ? If the padlock icon (??) is **open** ? Not authorized
- ? If the padlock icon (??) is **closed** ? Authorized

#### In Browser DevTools:
1. Open DevTools (F12)
2. Go to **Network** tab
3. Find your request to `/api/Admin/users`
4. Check **Request Headers**:
   ```
   ? Missing:
   Authorization: Bearer <token>
   
   ? Should have:
   Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
   ```

#### In Postman:
- Check **Headers** tab
- Ensure `Authorization: Bearer {{jwt_token}}` is present

---

## ?? Common Mistakes

### Mistake 1: Forgetting "Bearer" Prefix

```bash
? Wrong:
Authorization: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

? Correct:
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Mistake 2: Token Expired

Tokens expire after 60 minutes (default). Check logs:
```
ValidateLifetime = true  // Token expiration is checked
```

**Solution**: Login again to get a fresh token.

### Mistake 3: Wrong Credentials

```
Login failed: Invalid username or password
```

**Solution**: Check your database for correct username and ensure password matches.

### Mistake 4: Using HTTP Instead of HTTPS

Your API requires HTTPS:
```csharp
options.RequireHttpsMetadata = true;
```

**Solution**: Always use `https://localhost:7272`, not `http://localhost:7272`.

---

## ?? Complete Test Flow

```
???????????????????????????????????????????????????????????????????
? 1. LOGIN                                                        ?
?    POST /api/auth/login                                         ?
?    Body: { username: "admin", password: "Admin123!" }          ?
?    Response: { accessToken: "eyJ...", refreshToken: "xyz..." } ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 2. STORE TOKEN                                                  ?
?    localStorage.setItem('jwt', accessToken)                     ?
?    OR save to Postman environment variable                      ?
?    OR copy to Swagger Authorize dialog                          ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 3. MAKE AUTHORIZED REQUEST                                      ?
?    GET /api/admin/users                                         ?
?    Headers: { Authorization: "Bearer <token>" }                 ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 4. JWT VALIDATION                                               ?
?    ? Signature valid                                          ?
?    ? Not expired                                              ?
?    ? Issuer/Audience match                                    ?
?    ? Role claim = "1" (Admin)                                 ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 5. AUTHORIZATION CHECK                                          ?
?    [Authorize] ? User authenticated ?                          ?
?    [AuthorizeRoles(Roles.Admin)] ? User is Admin ?            ?
???????????????????????????????????????????????????????????????????
                         ?
                         ?
???????????????????????????????????????????????????????????????????
? 6. SUCCESS                                                      ?
?    Status: 200 OK                                               ?
?    Body: [ { userId: 1, username: "admin", ... } ]             ?
???????????????????????????????????????????????????????????????????
```

---

## ??? Troubleshooting Checklist

When you get 401 Unauthorized, check these in order:

- [ ] **1. Do you have users in the database?**
  ```sql
  SELECT * FROM users;
  ```
  If empty ? Create admin user first

- [ ] **2. Can you login successfully?**
  ```bash
  POST /api/auth/login
  ```
  If fails ? Check username/password

- [ ] **3. Did you copy the accessToken?**
  ```json
  { "accessToken": "eyJ..." }  ? Copy this entire string
  ```

- [ ] **4. Are you including "Bearer" prefix?**
  ```
  Authorization: Bearer eyJ...  ? Must have "Bearer "
  ```

- [ ] **5. Is the token expired?**
  - Decode at [jwt.io](https://jwt.io)
  - Check `exp` claim (Unix timestamp)
  - If expired ? Login again

- [ ] **6. Are you using HTTPS?**
  ```
  https://localhost:7272  ? Must be HTTPS
  ```

- [ ] **7. Is the API running?**
  - Check Visual Studio debugger
  - Check logs: `Logs/supermarketpos-*.log`

---

## ?? Quick Commands

### Check Database

```sql
-- Check if roles exist
SELECT * FROM roles;

-- Check if users exist
SELECT user_id, username, role_id, is_active FROM users;

-- Check user's role name
SELECT u.user_id, u.username, r.role_name, u.is_active
FROM users u
JOIN roles r ON u.role_id = r.role_id;
```

### Create Test Admin (If Database is Empty)

```sql
-- This is a temporary solution - use the API to create users after first setup
INSERT INTO users (username, password_hash, role_id, is_active, created_at)
VALUES ('admin', 'TEMP_HASH_REPLACE_ME', 1, true, CURRENT_TIMESTAMP);
```

**Note**: You need to hash the password properly. Use the API's `/api/admin/users` endpoint after creating the first admin user manually.

### Decode JWT Token

Visit [https://jwt.io](https://jwt.io) and paste your token to see:
- User ID (`sub`)
- Username (`name`)
- Role (`http://schemas.microsoft.com/ws/2008/06/identity/claims/role`)
- Expiration (`exp`)

---

## ? Success Indicators

You'll know it's working when:

1. **Login succeeds** ? You get a JWT token back
2. **Token is included** ? You see it in request headers
3. **Authentication passes** ? No more "DenyAnonymousAuthorizationRequirement" errors
4. **Authorization passes** ? No more "User.IsInRole must be true" errors
5. **You get data back** ? 200 OK with user list

---

## ?? Next Steps

After you successfully authenticate:

1. ? Test all admin endpoints
2. ? Create additional users via API
3. ? Test cashier login and verify they can't access admin endpoints
4. ? Test token refresh functionality
5. ? Test logout (token revocation)

---

## ?? Related Documentation

- **[JWT Authorization Troubleshooting](./JWT-Authorization-Troubleshooting.md)** - Detailed authorization debugging
- **[Admin Creation Process](./Admin-Creation-Process.md)** - How admin creation works
- **[User Management](./User-Management.md)** - Complete API reference
- **[Clean Architecture Guide](./Clean-Architecture-Guide.md)** - Project structure

---

## ?? Summary

**Your Current Error**: 401 Unauthorized because you're not sending a JWT token.

**Solution**:
1. Login via `/api/auth/login`
2. Copy the `accessToken` from response
3. Add header: `Authorization: Bearer <token>`
4. Call protected endpoints

**Quick Test in Swagger**:
1. Go to `https://localhost:7272/swagger`
2. POST `/api/Auth/login` with credentials
3. Copy `accessToken`
4. Click "Authorize" button
5. Enter `Bearer <token>`
6. Now all requests will work!

---

**Last Updated**: January 2026  
**Issue**: Missing JWT Token in Request  
**Status**: NEEDS USER ACTION ??
