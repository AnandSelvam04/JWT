# Auth & Admin API Endpoints (for Frontend)

Use this document from your Angular frontend to know which API endpoints exist, what they expect, and what they return.

Base API URL example (development):

- `https://localhost:5001/api`

All routes below are relative to `/api`.

---

## 1. AuthController (`/api/auth`)

### 1.1 Login

- Method: `POST`
- URL: `/api/auth/login`
- Auth: No token required
- Body (JSON):
```json
{
  "username": "string",
  "password": "string"
}
```
- Success `200 OK`:
```json
{
  "accessToken": "string",   // JWT
  "refreshToken": "string",  // long random token
  "expiresAt": "2025-01-01T12:34:56Z"
}
```
- Errors:
  - `400 BadRequest` – validation errors
  - `401 Unauthorized` – invalid username or password
  - `500 InternalServerError`

---

### 1.2 Refresh Token

- Method: `POST`
- URL: `/api/auth/refresh`
- Auth: No access token required
- Body (JSON):
```json
{
  "refreshToken": "string"
}
```
- Success `200 OK`:
```json
{
  "accessToken": "string",
  "refreshToken": "string",
  "expiresAt": "2025-01-01T12:34:56Z"
}
```
- Errors:
  - `400 BadRequest`
  - `401 Unauthorized` – refresh token invalid, expired, or revoked
  - `500 InternalServerError`

Use this to renew tokens when the access token is expired or about to expire.

---

### 1.3 Logout

- Method: `POST`
- URL: `/api/auth/logout`
- Auth: Access token required (`Authorization: Bearer <accessToken>`)
- Body (JSON):
```json
{
  "refreshToken": "string"
}
```
- Success `200 OK`:
```json
{
  "message": "Logout successful",
  "username": "string",
  "logoutTime": "2025-01-01T12:34:56Z"
}
```
- Errors:
  - `400 BadRequest`
  - `401 Unauthorized`
  - `500 InternalServerError`

Call this on frontend logout and then clear all stored tokens.

---

### 1.4 Validate Token

- Method: `GET`
- URL: `/api/auth/validate`
- Auth: Access token required
- Success `200 OK`:
```json
{
  "isValid": true,
  "userId": "string",
  "username": "string",
  "roleId": "string",
  "message": "Token is valid"
}
```
- Errors:
  - `401 Unauthorized` – token invalid or expired

Optional helper endpoint to check if the current token is still valid.

---

### 1.5 Get Current User

- Method: `GET`
- URL: `/api/auth/me`
- Auth: Access token required
- Success `200 OK`:
```json
{
  "id": "string",
  "username": "string",
  "roleId": "string"
}
```
- Errors:
  - `401 Unauthorized`

Use this to get current user info (for header/profile, role-based UI, etc.).

---

## 2. AdminController (`/api/admin`)

All Admin endpoints:

- Base route: `/api/admin/...`
- Require Admin role: `Authorization: Bearer <accessToken>` with admin user.

### 2.1 Create User

- Method: `POST`
- URL: `/api/admin/users`
- Auth: Admin only
- Body (JSON) – example shape (depends on your DTO):
```json
{
  "username": "string",
  "password": "string",
  "roleId": 1,
  "isActive": true
}
```
- Success `201 Created`:
```json
{
  "userId": 1,
  "username": "string",
  "roleId": 1,
  "isActive": true
}
```
- Errors:
  - `400 BadRequest` – validation error or username already exists
  - `401 Unauthorized`
  - `403 Forbidden` – not admin
  - `404 NotFound` – role not found
  - `500 InternalServerError`

Use in an Admin "Create User" form.

---

### 2.2 Change User Password

- Method: `PUT`
- URL: `/api/admin/users/{id}/password`
- Auth: Admin only
- Route param: `{id}` – user id
- Body (JSON) – example:
```json
{
  "userId": 1,
  "newPassword": "string"
}
```
(`userId` must match the `{id}` in the URL.)
- Success `200 OK`:
```json
{
  "message": "Password changed successfully. All refresh tokens have been revoked."
}
```
- Errors:
  - `400 BadRequest` – validation or id mismatch
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound` – user not found
  - `500 InternalServerError`

Use in an Admin "Change Password" action.

---

### 2.3 Get All Users

- Method: `GET`
- URL: `/api/admin/users`
- Auth: Admin only
- Success `200 OK`:
```json
[
  {
    "userId": 1,
    "username": "string",
    "roleId": 1,
    "isActive": true
  }
]
```
- Errors:
  - `401 Unauthorized`
  - `403 Forbidden`
  - `500 InternalServerError`

Use to populate an Admin users table.

---

### 2.4 Get User By Id

- Method: `GET`
- URL: `/api/admin/users/{id}`
- Auth: Admin only
- Success `200 OK`:
```json
{
  "userId": 1,
  "username": "string",
  "roleId": 1,
  "isActive": true
}
```
- Errors:
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound`
  - `500 InternalServerError`

Use for user detail view or to pre-fill an edit form.

---

### 2.5 Update User

- Method: `PUT`
- URL: `/api/admin/users/{id}`
- Auth: Admin only
- Body (JSON) – example:
```json
{
  "userId": 1,
  "username": "string",
  "roleId": 1,
  "isActive": true
}
```
(`userId` must match `{id}`.)
- Success `200 OK`:
```json
{
  "userId": 1,
  "username": "string",
  "roleId": 1,
  "isActive": true
}
```
- Errors:
  - `400 BadRequest` – validation, id mismatch, or username conflict
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound` – user or role not found
  - `500 InternalServerError`

Use in an Admin "Edit User" form.

---

### 2.6 Activate User

- Method: `PUT`
- URL: `/api/admin/users/{id}/activate`
- Auth: Admin only
- Success `200 OK`:
```json
{
  "message": "User activated successfully"
}
```
- Errors:
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound`
  - `500 InternalServerError`

Use to re-activate a previously deactivated user.

---

### 2.7 Deactivate User

- Method: `PUT`
- URL: `/api/admin/users/{id}/deactivate`
- Auth: Admin only
- Success `200 OK`:
```json
{
  "message": "User deactivated successfully. All refresh tokens have been revoked."
}
```
- Errors:
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound`
  - `500 InternalServerError`

Use to disable a user and force logout on all devices.

---

### 2.8 Delete User

- Method: `DELETE`
- URL: `/api/admin/users/{id}`
- Auth: Admin only
- Success `204 NoContent` – no response body.
- Errors:
  - `401 Unauthorized`
  - `403 Forbidden`
  - `404 NotFound`
  - `500 InternalServerError`

Use in an Admin "Delete User" action.

---

## 3. Angular Frontend Tips

- For protected endpoints, always send the header:

```ts
const headers = {
  Authorization: `Bearer ${accessToken}`
};
```

- Typical flow:
  - Call `/api/auth/login` to get tokens.
  - Store `accessToken` + `refreshToken` (e.g. in localStorage or a service).
  - Use `accessToken` in all protected calls.
  - When `accessToken` expires, call `/api/auth/refresh` with `refreshToken`.
  - On logout, call `/api/auth/logout` and then clear tokens.

This file should give you enough information to build Angular services and components against the Auth and Admin APIs.
