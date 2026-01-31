# JWT Authentication Service

## Overview

This document describes the JWT (JSON Web Token) authentication implementation in the SuperMarketPOS API. The authentication system provides secure user login, token-based authorization, and automatic token refresh capabilities.

## Architecture

### Components

- **AuthService**: Core authentication service implementing JWT token generation and validation
- **JWT Bearer Authentication**: Token-based authentication middleware
- **Refresh Token Rotation**: Secure token refresh mechanism with automatic revocation
- **Password Hashing**: Industry-standard password hashing using ASP.NET Core Identity

## Features

✅ **Secure Authentication**
- Password hashing with `PasswordHasher<T>`
- JWT token generation with configurable expiration
- Token validation on protected endpoints

✅ **Refresh Token Support**
- Long-lived refresh tokens (7 days)
- One-time use tokens with automatic revocation
- Seamless token renewal without re-authentication

✅ **Security Best Practices**
- Minimum 256-bit signing keys
- Token expiration enforcement
- User activity validation
- HTTPS enforcement (production)

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=supermarket_pos;Username=postgres;Password=YourPassword"
  },
  "Jwt": {
    "Key": "U3VwZXJNYXJrZXRQT1NfU2VjdXJlX0tleV8yMDI1X1NlY3VyZV9TaWduaW5nX0tleV8zMjBiaXRz",
    "Issuer": "SuperMarketPOS",
    "Audience": "SuperMarketPOSUsers",
    "ExpiryMinutes": 15
  }
}
```

### Configuration Parameters

| Parameter | Description | Default Value |
|-----------|-------------|---------------|
| `Jwt:Key` | Secret signing key (Base64 or UTF8, min 256 bits) | Required |
| `Jwt:Issuer` | Token issuer identifier | SuperMarketPOS |
| `Jwt:Audience` | Token audience identifier | SuperMarketPOSUsers |
| `Jwt:ExpiryMinutes` | Access token lifetime in minutes | 15 |

## Service Registration

### Program.cs

```csharp
using SuperMarketPOS.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddApplicationServices(); // Registers AuthService

var app = builder.Build();

// Configure middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();
```

### Extension Methods

```csharp
// ServiceCollectionExtension.cs
public static IServiceCollection AddJwtAuthentication(
    this IServiceCollection services, 
    IConfiguration config)
{
    // JWT configuration and registration
}

// ServiceRegisterExtension.cs
public static IServiceCollection AddApplicationServices(
    this IServiceCollection services)
{
    services.AddScoped<IAuthService, AuthService>();
    return services;
}
```

## API Endpoints

### 1. Login

**Endpoint:** `POST /api/auth/login`

**Request Body:**
```json
{
  "username": "admin",
  "password": "SecurePassword123"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64-encoded-refresh-token",
  "expiresAt": "2025-01-15T10:30:00Z"
}
```

**Error Responses:**
- `401 Unauthorized`: Invalid username or password
- `400 Bad Request`: Missing required fields

### 2. Refresh Token

**Endpoint:** `POST /api/auth/refresh`

**Request Body:**
```json
{
  "refreshToken": "base64-encoded-refresh-token"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "new-base64-encoded-refresh-token",
  "expiresAt": "2025-01-15T10:45:00Z"
}
```

**Error Responses:**
- `401 Unauthorized`: Invalid or expired refresh token
- `401 Unauthorized`: User not found or inactive

## Token Structure

### Access Token (JWT)

**Header:**
```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

**Payload:**
```json
{
  "sub": "123",           // User ID
  "name": "admin",        // Username
  "role": "1",            // Role ID
  "jti": "unique-guid",   // JWT ID
  "iss": "SuperMarketPOS",
  "aud": "SuperMarketPOSUsers",
  "exp": 1736939400,      // Expiration timestamp
  "iat": 1736938500       // Issued at timestamp
}
```

### Refresh Token

- **Format**: Base64-encoded random 64-byte string
- **Storage**: Database (RefreshTokens table)
- **Lifetime**: 7 days
- **Usage**: One-time use (revoked after refresh)

## Authentication Flow

### Initial Login

```
Client                      API                     Database
  |                          |                          |
  |---(1) POST /login------->|                          |
  |    {username, password}  |                          |
  |                          |---(2) Query User-------->|
  |                          |<---(3) User Data---------|
  |                          |---(4) Verify Password--->|
  |                          |---(5) Generate JWT------>|
  |                          |---(6) Create RefreshToken>|
  |                          |---(7) Save Token-------->|
  |<---(8) {accessToken,-----|                          |
  |         refreshToken}    |                          |
```

### Token Refresh

```
Client                      API                     Database
  |                          |                          |
  |---(1) POST /refresh----->|                          |
  |    {refreshToken}        |                          |
  |                          |---(2) Validate Token---->|
  |                          |<---(3) Token Valid-------|
  |                          |---(4) Get User---------->|
  |                          |<---(5) User Data---------|
  |                          |---(6) Revoke Old Token-->|
  |                          |---(7) Generate New JWT-->|
  |                          |---(8) Create New Refresh>|
  |                          |---(9) Save New Token---->|
  |<---(10) {accessToken,---|                          |
  |          refreshToken}   |                          |
```

## Database Schema

### Users Table

```sql
CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(100) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role_id INT NOT NULL,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW()
);
```

### RefreshTokens Table

```sql
CREATE TABLE refresh_tokens (
    id SERIAL PRIMARY KEY,
    user_id INT NOT NULL,
    token VARCHAR(255) NOT NULL UNIQUE,
    expires_at TIMESTAMP NOT NULL,
    is_revoked BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW(),
    FOREIGN KEY (user_id) REFERENCES users(id)
);
```

## Angular Client Implementation (Recommended for SuperMarketPOS)

### Project Structure

```
src/
├── app/
│   ├── core/
│   │   ├── models/
│   │   │   ├── auth.models.ts
│   │   │   └── user.model.ts
│   │   ├── services/
│   │   │   ├── auth.service.ts
│   │   │   └── token-storage.service.ts
│   │   ├── interceptors/
│   │   │   ├── auth.interceptor.ts
│   │   │   └── error.interceptor.ts
│   │   └── guards/
│   │       ├── auth.guard.ts
│   │       └── role.guard.ts
│   ├── features/
│   │   └── auth/
│   │       ├── login/
│   │       │   ├── login.component.ts
│   │       │   ├── login.component.html
│   │       │   └── login.component.css
│   │       └── auth-routing.module.ts
│   └── shared/
│       └── constants/
│           └── api.constants.ts
└── environments/
    ├── environment.ts
    └── environment.prod.ts
```

### 1. Environment Configuration

```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiUrl: 'https://localhost:7001/api',  // Your SuperMarketPOS API URL
  tokenExpiryBuffer: 60000 // Refresh 1 minute before expiry
};

// src/environments/environment.prod.ts
export const environment = {
  production: true,
  apiUrl: 'https://api.supermarketpos.com/api',
  tokenExpiryBuffer: 60000
};
```

### 2. API Constants

```typescript
// src/app/shared/constants/api.constants.ts
export const API_ENDPOINTS = {
  AUTH: {
    LOGIN: '/auth/login',
    REFRESH: '/auth/refresh',
    LOGOUT: '/auth/logout'
  },
  PRODUCTS: '/products',
  SALES: '/sales',
  INVENTORY: '/inventory'
};
```

### 3. Auth Models

```typescript
// src/app/core/models/auth.models.ts
export interface LoginRequest {
  username: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
}

export interface JwtPayload {
  sub: string;        // User ID
  name: string;       // Username
  role: string;       // Role ID
  jti: string;        // JWT ID
  iss: string;        // Issuer
  aud: string;        // Audience
  exp: number;        // Expiration timestamp
  iat: number;        // Issued at timestamp
}

// src/app/core/models/user.model.ts
export interface User {
  id: number;
  username: string;
  roleId: number;
  roleName?: string;
}
```

### 4. Token Storage Service

```typescript
// src/app/core/services/token-storage.service.ts
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class TokenStorageService {
  private readonly ACCESS_TOKEN_KEY = 'smp_access_token';
  private readonly REFRESH_TOKEN_KEY = 'smp_refresh_token';
  private readonly TOKEN_EXPIRY_KEY = 'smp_token_expiry';

  // Store tokens (access token in memory, refresh in sessionStorage)
  saveTokens(accessToken: string, refreshToken: string, expiresAt: string): void {
    sessionStorage.setItem(this.ACCESS_TOKEN_KEY, accessToken);
    sessionStorage.setItem(this.REFRESH_TOKEN_KEY, refreshToken);
    sessionStorage.setItem(this.TOKEN_EXPIRY_KEY, expiresAt);
  }

  getAccessToken(): string | null {
    return sessionStorage.getItem(this.ACCESS_TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return sessionStorage.getItem(this.REFRESH_TOKEN_KEY);
  }

  getTokenExpiry(): Date | null {
    const expiry = sessionStorage.getItem(this.TOKEN_EXPIRY_KEY);
    return expiry ? new Date(expiry) : null;
  }

  clearTokens(): void {
    sessionStorage.removeItem(this.ACCESS_TOKEN_KEY);
    sessionStorage.removeItem(this.REFRESH_TOKEN_KEY);
    sessionStorage.removeItem(this.TOKEN_EXPIRY_KEY);
  }

  isTokenExpired(): boolean {
    const expiry = this.getTokenExpiry();
    if (!expiry) return true;
    return new Date().getTime() >= expiry.getTime();
  }

  // Decode JWT payload
  decodeToken(token: string): JwtPayload | null {
    try {
      const base64Url = token.split('.')[1];
      const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
      const jsonPayload = decodeURIComponent(
        atob(base64)
          .split('')
          .map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
          .join('')
      );
      return JSON.parse(jsonPayload);
    } catch (error) {
      console.error('Error decoding token:', error);
      return null;
    }
  }
}
```

### 5. Auth Service

```typescript
// src/app/core/services/auth.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, throwError } from 'rxjs';
import { map, tap, catchError } from 'rxjs/operators';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { API_ENDPOINTS } from '../../shared/constants/api.constants';
import { LoginRequest, LoginResponse, RefreshTokenRequest, JwtPayload } from '../models/auth.models';
import { User } from '../models/user.model';
import { TokenStorageService } from './token-storage.service';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private currentUserSubject = new BehaviorSubject<User | null>(null);
  public currentUser$ = this.currentUserSubject.asObservable();

  private isAuthenticatedSubject = new BehaviorSubject<boolean>(false);
  public isAuthenticated$ = this.isAuthenticatedSubject.asObservable();

  private refreshTokenTimeout?: NodeJS.Timeout;

  constructor(
    private http: HttpClient,
    private tokenStorage: TokenStorageService,
    private router: Router
  ) {
    this.checkAuthStatus();
  }

  /**
   * Login user
   */
  login(credentials: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(
        `${environment.apiUrl}${API_ENDPOINTS.AUTH.LOGIN}`,
        credentials
      )
      .pipe(
        tap(response => this.handleAuthSuccess(response)),
        catchError(error => {
          console.error('Login failed:', error);
          return throwError(() => error);
        })
      );
  }

  /**
   * Refresh access token
   */
  refreshToken(): Observable<LoginResponse> {
    const refreshToken = this.tokenStorage.getRefreshToken();

    if (!refreshToken) {
      return throwError(() => new Error('No refresh token available'));
    }

    const request: RefreshTokenRequest = { refreshToken };

    return this.http
      .post<LoginResponse>(
        `${environment.apiUrl}${API_ENDPOINTS.AUTH.REFRESH}`,
        request
      )
      .pipe(
        tap(response => this.handleAuthSuccess(response)),
        catchError(error => {
          console.error('Token refresh failed:', error);
          this.logout();
          return throwError(() => error);
        })
      );
  }

  /**
   * Logout user
   */
  logout(): void {
    this.stopRefreshTokenTimer();
    this.tokenStorage.clearTokens();
    this.currentUserSubject.next(null);
    this.isAuthenticatedSubject.next(false);
    this.router.navigate(['/login']);
  }

  /**
   * Get current user from token
   */
  getCurrentUser(): User | null {
    const token = this.tokenStorage.getAccessToken();
    if (!token) return null;

    const payload = this.tokenStorage.decodeToken(token);
    if (!payload) return null;

    return {
      id: parseInt(payload.sub, 10),
      username: payload.name,
      roleId: parseInt(payload.role, 10)
    };
  }

  /**
   * Check if user is authenticated
   */
  isAuthenticated(): boolean {
    const token = this.tokenStorage.getAccessToken();
    return !!token && !this.tokenStorage.isTokenExpired();
  }

  /**
   * Get user role
   */
  getUserRole(): number | null {
    const user = this.getCurrentUser();
    return user ? user.roleId : null;
  }

  /**
   * Check if user has specific role
   */
  hasRole(roleId: number): boolean {
    const userRole = this.getUserRole();
    return userRole === roleId;
  }

  // Private methods

  private handleAuthSuccess(response: LoginResponse): void {
    this.tokenStorage.saveTokens(
      response.accessToken,
      response.refreshToken,
      response.expiresAt
    );

    const user = this.getCurrentUser();
    this.currentUserSubject.next(user);
    this.isAuthenticatedSubject.next(true);

    this.startRefreshTokenTimer();
  }

  private checkAuthStatus(): void {
    if (this.isAuthenticated()) {
      const user = this.getCurrentUser();
      this.currentUserSubject.next(user);
      this.isAuthenticatedSubject.next(true);
      this.startRefreshTokenTimer();
    }
  }

  private startRefreshTokenTimer(): void {
    const expiry = this.tokenStorage.getTokenExpiry();
    if (!expiry) return;

    const timeout = expiry.getTime() - Date.now() - environment.tokenExpiryBuffer;

    this.refreshTokenTimeout = setTimeout(() => {
      this.refreshToken().subscribe();
    }, timeout);
  }

  private stopRefreshTokenTimer(): void {
    if (this.refreshTokenTimeout) {
      clearTimeout(this.refreshTokenTimeout);
    }
  }
}
```

### 6. HTTP Interceptors

```typescript
// src/app/core/interceptors/auth.interceptor.ts
import { Injectable } from '@angular/core';
import {
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpInterceptor,
  HttpErrorResponse
} from '@angular/common/http';
import { Observable, throwError, BehaviorSubject } from 'rxjs';
import { catchError, filter, take, switchMap } from 'rxjs/operators';
import { TokenStorageService } from '../services/token-storage.service';
import { AuthService } from '../services/auth.service';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  private isRefreshing = false;
  private refreshTokenSubject: BehaviorSubject<string | null> = new BehaviorSubject<string | null>(null);

  constructor(
    private tokenStorage: TokenStorageService,
    private authService: AuthService
  ) {}

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    // Add access token to request
    const token = this.tokenStorage.getAccessToken();
    if (token) {
      request = this.addTokenToRequest(request, token);
    }

    return next.handle(request).pipe(
      catchError(error => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          return this.handle401Error(request, next);
        }
        return throwError(() => error);
      })
    );
  }

  private addTokenToRequest(request: HttpRequest<unknown>, token: string): HttpRequest<unknown> {
    return request.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`
      }
    });
  }

  private handle401Error(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    if (!this.isRefreshing) {
      this.isRefreshing = true;
      this.refreshTokenSubject.next(null);

      return this.authService.refreshToken().pipe(
        switchMap((response) => {
          this.isRefreshing = false;
          this.refreshTokenSubject.next(response.accessToken);
          return next.handle(this.addTokenToRequest(request, response.accessToken));
        }),
        catchError((error) => {
          this.isRefreshing = false;
          this.authService.logout();
          return throwError(() => error);
        })
      );
    }

    return this.refreshTokenSubject.pipe(
      filter(token => token !== null),
      take(1),
      switchMap(token => next.handle(this.addTokenToRequest(request, token!)))
    );
  }
}

// src/app/core/interceptors/error.interceptor.ts
import { Injectable } from '@angular/core';
import {
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpInterceptor,
  HttpErrorResponse
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { Router } from '@angular/router';

@Injectable()
export class ErrorInterceptor implements HttpInterceptor {
  constructor(private router: Router) {}

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(request).pipe(
      catchError((error: HttpErrorResponse) => {
        let errorMessage = 'An error occurred';

        if (error.error instanceof ErrorEvent) {
          // Client-side error
          errorMessage = `Error: ${error.error.message}`;
        } else {
          // Server-side error
          switch (error.status) {
            case 400:
              errorMessage = 'Bad Request: ' + (error.error?.message || 'Invalid data');
              break;
            case 401:
              errorMessage = 'Unauthorized: Please log in again';
              break;
            case 403:
              errorMessage = 'Forbidden: You do not have permission';
              break;
            case 404:
              errorMessage = 'Not Found: Resource does not exist';
              break;
            case 500:
              errorMessage = 'Internal Server Error: Please try again later';
              break;
            default:
              errorMessage = `Error ${error.status}: ${error.message}`;
          }
        }

        console.error(errorMessage);
        return throwError(() => new Error(errorMessage));
      })
    );
  }
}
```

### 7. Route Guards

```typescript
// src/app/core/guards/auth.guard.ts
import { Injectable } from '@angular/core';
import { Router, CanActivate, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({
  providedIn: 'root'
})
export class AuthGuard implements CanActivate {
  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  canActivate(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): boolean {
    if (this.authService.isAuthenticated()) {
      return true;
    }

    // Redirect to login with return URL
    this.router.navigate(['/login'], { 
      queryParams: { returnUrl: state.url }
    });
    return false;
  }
}

// src/app/core/guards/role.guard.ts
import { Injectable } from '@angular/core';
import { Router, CanActivate, ActivatedRouteSnapshot } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({
  providedIn: 'root'
})
export class RoleGuard implements CanActivate {
  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  canActivate(route: ActivatedRouteSnapshot): boolean {
    const requiredRole = route.data['role'] as number;

    if (this.authService.hasRole(requiredRole)) {
      return true;
    }

    // Redirect to unauthorized page
    this.router.navigate(['/unauthorized']);
    return false;
  }
}
```

### 8. Login Component

```typescript
// src/app/features/auth/login/login.component.ts
import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent implements OnInit {
  loginForm!: FormGroup;
  loading = false;
  errorMessage = '';
  returnUrl = '/dashboard';

  constructor(
    private formBuilder: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    // Initialize form
    this.loginForm = this.formBuilder.group({
      username: ['', [Validators.required, Validators.minLength(3)]],
      password: ['', [Validators.required, Validators.minLength(6)]]
    });

    // Get return URL from route parameters or default to '/dashboard'
    this.returnUrl = this.route.snapshot.queryParams['returnUrl'] || '/dashboard';

    // Redirect if already logged in
    if (this.authService.isAuthenticated()) {
      this.router.navigate([this.returnUrl]);
    }
  }

  get f() {
    return this.loginForm.controls;
  }

  onSubmit(): void {
    if (this.loginForm.invalid) {
      return;
    }

    this.loading = true;
    this.errorMessage = '';

    this.authService.login(this.loginForm.value).subscribe({
      next: () => {
        this.router.navigate([this.returnUrl]);
      },
      error: (error) => {
        this.errorMessage = error.error?.message || 'Login failed. Please check your credentials.';
        this.loading = false;
      }
    });
  }
}
```

```html
<!-- src/app/features/auth/login/login.component.html -->
<div class="login-container">
  <div class="login-card">
    <h2>SuperMarket POS</h2>
    <h3>Sign In</h3>

    <form [formGroup]="loginForm" (ngSubmit)="onSubmit()">
      <div class="form-group">
        <label for="username">Username</label>
        <input 
          type="text" 
          id="username" 
          formControlName="username"
          class="form-control"
          [class.is-invalid]="f['username'].invalid && f['username'].touched"
        />
        <div *ngIf="f['username'].invalid && f['username'].touched" class="invalid-feedback">
          <span *ngIf="f['username'].errors?.['required']">Username is required</span>
          <span *ngIf="f['username'].errors?.['minlength']">Username must be at least 3 characters</span>
        </div>
      </div>

      <div class="form-group">
        <label for="password">Password</label>
        <input 
          type="password" 
          id="password" 
          formControlName="password"
          class="form-control"
          [class.is-invalid]="f['password'].invalid && f['password'].touched"
        />
        <div *ngIf="f['password'].invalid && f['password'].touched" class="invalid-feedback">
          <span *ngIf="f['password'].errors?.['required']">Password is required</span>
          <span *ngIf="f['password'].errors?.['minlength']">Password must be at least 6 characters</span>
        </div>
      </div>

      <div *ngIf="errorMessage" class="alert alert-danger">
        {{ errorMessage }}
      </div>

      <button 
        type="submit" 
        class="btn btn-primary btn-block"
        [disabled]="loading || loginForm.invalid"
      >
        <span *ngIf="loading" class="spinner-border spinner-border-sm mr-1"></span>
        Sign In
      </button>
    </form>
  </div>
</div>
```

### 9. App Module Configuration

```typescript
// src/app/app.module.ts
import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { HttpClientModule, HTTP_INTERCEPTORS } from '@angular/common/http';
import { ReactiveFormsModule } from '@angular/forms';

import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';

// Interceptors
import { AuthInterceptor } from './core/interceptors/auth.interceptor';
import { ErrorInterceptor } from './core/interceptors/error.interceptor';

@NgModule({
  declarations: [
    AppComponent
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    HttpClientModule,
    ReactiveFormsModule
  ],
  providers: [
    { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true },
    { provide: HTTP_INTERCEPTORS, useClass: ErrorInterceptor, multi: true }
  ],
  bootstrap: [AppComponent]
})
export class AppModule { }
```

### 10. Routing Configuration

```typescript
// src/app/app-routing.module.ts
import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from './core/guards/auth.guard';
import { RoleGuard } from './core/guards/role.guard';

const routes: Routes = [
  {
    path: 'login',
    loadChildren: () => import('./features/auth/auth.module').then(m => m.AuthModule)
  },
  {
    path: 'dashboard',
    canActivate: [AuthGuard],
    loadChildren: () => import('./features/dashboard/dashboard.module').then(m => m.DashboardModule)
  },
  {
    path: 'admin',
    canActivate: [AuthGuard, RoleGuard],
    data: { role: 1 }, // Admin role ID
    loadChildren: () => import('./features/admin/admin.module').then(m => m.AdminModule)
  },
  {
    path: '',
    redirectTo: '/dashboard',
    pathMatch: 'full'
  },
  {
    path: '**',
    redirectTo: '/dashboard'
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
```

### 11. Usage in Components

```typescript
// Example: Product List Component
import { Component, OnInit } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';
import { User } from '../../core/models/user.model';

@Component({
  selector: 'app-product-list',
  template: `
    <div class="container">
      <h2>Products</h2>
      <p>Welcome, {{ currentUser?.username }}!</p>
      <button (click)="logout()" class="btn btn-danger">Logout</button>

      <!-- Product list here -->
    </div>
  `
})
export class ProductListComponent implements OnInit {
  currentUser: User | null = null;

  constructor(private authService: AuthService) {}

  ngOnInit(): void {
    this.authService.currentUser$.subscribe(user => {
      this.currentUser = user;
    });
  }

  logout(): void {
    this.authService.logout();
  }
}
```

### 12. CORS Configuration (Backend)

Add this to your `Program.cs`:

```csharp
// Add CORS policy for Angular app
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200") // Angular dev server
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Use CORS
app.UseCors("AngularApp");
```

## Alternative Client Implementations

### React/Vue (Minimal Example)

```typescript
// Minimal implementation for React/Vue
class AuthService {
  private accessToken: string | null = null;

  async login(username: string, password: string) {
    const response = await fetch('https://localhost:7001/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password })
    });

    if (response.ok) {
      const data = await response.json();
      this.accessToken = data.accessToken;
      sessionStorage.setItem('refreshToken', data.refreshToken);
      return data;
    }
    throw new Error('Login failed');
  }

  async refreshToken() {
    const refreshToken = sessionStorage.getItem('refreshToken');
    if (!refreshToken) throw new Error('No refresh token');

    const response = await fetch('https://localhost:7001/api/auth/refresh', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken })
    });

    if (response.ok) {
      const data = await response.json();
      this.accessToken = data.accessToken;
      sessionStorage.setItem('refreshToken', data.refreshToken);
      return data.accessToken;
    }

    this.logout();
    throw new Error('Session expired');
  }

  logout() {
    this.accessToken = null;
    sessionStorage.removeItem('refreshToken');
    window.location.href = '/login';
  }
}
```

## Security Considerations

### Production Checklist

**Backend (.NET API):**
- [ ] Use strong, randomly generated JWT signing keys (minimum 256 bits)
- [ ] Store signing keys securely (Azure Key Vault, AWS Secrets Manager, etc.)
- [ ] Enable HTTPS enforcement (`RequireHttpsMetadata = true`)
- [ ] Use short-lived access tokens (15 minutes recommended)
- [ ] Implement refresh token rotation
- [ ] Monitor and log authentication failures
- [ ] Implement rate limiting on auth endpoints
- [ ] Add IP whitelisting for sensitive operations
- [ ] Regularly rotate signing keys
- [ ] Implement token revocation lists for compromised tokens
- [ ] Add multi-factor authentication (MFA) for sensitive roles

**Frontend (Angular):**
- [ ] Store refresh tokens in sessionStorage (not localStorage for better security)
- [ ] Never store tokens in cookies without httpOnly flag
- [ ] Implement Content Security Policy (CSP)
- [ ] Sanitize all user inputs
- [ ] Use Angular's built-in XSS protection
- [ ] Implement proper CORS configuration
- [ ] Clear tokens on logout and session expiry
- [ ] Use environment-specific API URLs
- [ ] Enable production mode for Angular builds
- [ ] Implement route guards for all protected routes
- [ ] Add role-based access control (RBAC)
- [ ] Validate JWT expiration on client-side

### Common Vulnerabilities

❌ **Don't:**
- Store JWTs in localStorage (XSS vulnerable) - use sessionStorage or memory
- Use weak signing keys (<256 bits)
- Never expire tokens
- Reuse refresh tokens
- Log tokens in application logs or console
- Transmit tokens over HTTP
- Store sensitive data in JWT payload
- Trust client-side validation alone
- Ignore CORS policies
- Hard-code API URLs or secrets

✅ **Do:**
- Use HTTPS everywhere (backend and frontend)
- Validate tokens on every request (backend)
- Implement proper CORS policies
- Add rate limiting on auth endpoints
- Monitor suspicious activity
- Rotate refresh tokens after use
- Revoke tokens on password change
- Use environment variables for configuration
- Implement proper error handling
- Add logging and monitoring
- Use Angular interceptors for token management
- Implement automatic token refresh
- Clear tokens on browser close (sessionStorage)

### Angular Security Best Practices

1. **Token Storage Strategy:**
```typescript
// Recommended: Use sessionStorage (cleared on browser close)
sessionStorage.setItem('token', token);

// For persistent login: Use secure cookie (httpOnly, Secure, SameSite)
// Implemented on backend, not accessible via JavaScript

// Avoid: localStorage (persists across sessions, XSS risk)
```

2. **Content Security Policy:**
```html
<!-- index.html -->
<meta http-equiv="Content-Security-Policy" 
      content="default-src 'self'; 
               script-src 'self' 'unsafe-inline'; 
               style-src 'self' 'unsafe-inline'; 
               connect-src 'self' https://localhost:7001;">
```

3. **Environment Configuration:**
```typescript
// Never commit secrets to repository
// Use Angular environment files properly
export const environment = {
  production: true,
  apiUrl: 'https://api.supermarketpos.com/api',
  // Never put JWT secrets here - they belong on backend only
};
```

4. **Input Sanitization:**
```typescript
import { DomSanitizer } from '@angular/platform-browser';

constructor(private sanitizer: DomSanitizer) {}

// Sanitize user input before display
const safeHtml = this.sanitizer.sanitize(SecurityContext.HTML, userInput);
```

## Testing

### Backend Unit Tests (.NET)

```csharp
[Fact]
public async Task LoginAsync_ValidCredentials_ReturnsTokens()
{
    // Arrange
    var authService = CreateAuthService();
    var request = new LoginRequest 
    { 
        Username = "testuser", 
        Password = "ValidPassword123" 
    };

    // Act
    var response = await authService.LoginAsync(request);

    // Assert
    Assert.NotNull(response);
    Assert.NotEmpty(response.AccessToken);
    Assert.NotEmpty(response.RefreshToken);
    Assert.True(response.ExpiresAt > DateTime.UtcNow);
}

[Fact]
public async Task RefreshAsync_ValidToken_ReturnsNewTokens()
{
    // Arrange
    var authService = CreateAuthService();
    var refreshToken = await CreateValidRefreshToken();

    // Act
    var response = await authService.RefreshAsync(
        new RefreshTokenRequest { RefreshToken = refreshToken }
    );

    // Assert
    Assert.NotNull(response);
    Assert.NotEmpty(response.AccessToken);
    Assert.NotEqual(refreshToken, response.RefreshToken);
}
```

### Angular Unit Tests

```typescript
// auth.service.spec.ts
import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';
import { TokenStorageService } from './token-storage.service';
import { environment } from '../../../environments/environment';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let tokenStorage: TokenStorageService;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [
        AuthService,
        TokenStorageService,
        {
          provide: Router,
          useValue: { navigate: jasmine.createSpy('navigate') }
        }
      ]
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    tokenStorage = TestBed.inject(TokenStorageService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should login successfully', (done) => {
    const mockCredentials = { username: 'admin', password: 'password123' };
    const mockResponse = {
      accessToken: 'mock.access.token',
      refreshToken: 'mockRefreshToken',
      expiresAt: new Date(Date.now() + 900000).toISOString()
    };

    service.login(mockCredentials).subscribe(response => {
      expect(response).toEqual(mockResponse);
      expect(tokenStorage.getAccessToken()).toBe(mockResponse.accessToken);
      done();
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(mockCredentials);
    req.flush(mockResponse);
  });

  it('should refresh token successfully', (done) => {
    spyOn(tokenStorage, 'getRefreshToken').and.returnValue('oldRefreshToken');

    const mockResponse = {
      accessToken: 'new.access.token',
      refreshToken: 'newRefreshToken',
      expiresAt: new Date(Date.now() + 900000).toISOString()
    };

    service.refreshToken().subscribe(response => {
      expect(response).toEqual(mockResponse);
      done();
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/auth/refresh`);
    expect(req.request.method).toBe('POST');
    req.flush(mockResponse);
  });

  it('should logout and clear tokens', () => {
    spyOn(tokenStorage, 'clearTokens');

    service.logout();

    expect(tokenStorage.clearTokens).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should return true when authenticated', () => {
    spyOn(tokenStorage, 'getAccessToken').and.returnValue('valid.token');
    spyOn(tokenStorage, 'isTokenExpired').and.returnValue(false);

    expect(service.isAuthenticated()).toBe(true);
  });

  it('should return false when not authenticated', () => {
    spyOn(tokenStorage, 'getAccessToken').and.returnValue(null);

    expect(service.isAuthenticated()).toBe(false);
  });
});

// auth.guard.spec.ts
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthGuard } from './auth.guard';
import { AuthService } from '../services/auth.service';

describe('AuthGuard', () => {
  let guard: AuthGuard;
  let authService: jasmine.SpyObj<AuthService>;
  let router: jasmine.SpyObj<Router>;

  beforeEach(() => {
    const authServiceSpy = jasmine.createSpyObj('AuthService', ['isAuthenticated']);
    const routerSpy = jasmine.createSpyObj('Router', ['navigate']);

    TestBed.configureTestingModule({
      providers: [
        AuthGuard,
        { provide: AuthService, useValue: authServiceSpy },
        { provide: Router, useValue: routerSpy }
      ]
    });

    guard = TestBed.inject(AuthGuard);
    authService = TestBed.inject(AuthService) as jasmine.SpyObj<AuthService>;
    router = TestBed.inject(Router) as jasmine.SpyObj<Router>;
  });

  it('should allow access when authenticated', () => {
    authService.isAuthenticated.and.returnValue(true);

    const result = guard.canActivate({} as any, { url: '/dashboard' } as any);

    expect(result).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('should redirect to login when not authenticated', () => {
    authService.isAuthenticated.and.returnValue(false);

    const result = guard.canActivate({} as any, { url: '/dashboard' } as any);

    expect(result).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith(
      ['/login'],
      { queryParams: { returnUrl: '/dashboard' } }
    );
  });
});

// login.component.spec.ts
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { LoginComponent } from './login.component';
import { AuthService } from '../../../core/services/auth.service';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let authService: jasmine.SpyObj<AuthService>;
  let router: jasmine.SpyObj<Router>;

  beforeEach(async () => {
    const authServiceSpy = jasmine.createSpyObj('AuthService', ['login', 'isAuthenticated']);
    const routerSpy = jasmine.createSpyObj('Router', ['navigate']);

    await TestBed.configureTestingModule({
      declarations: [LoginComponent],
      imports: [ReactiveFormsModule],
      providers: [
        { provide: AuthService, useValue: authServiceSpy },
        { provide: Router, useValue: routerSpy }
      ]
    }).compileComponents();

    authService = TestBed.inject(AuthService) as jasmine.SpyObj<AuthService>;
    router = TestBed.inject(Router) as jasmine.SpyObj<Router>;
  });

  beforeEach(() => {
    authService.isAuthenticated.and.returnValue(false);
    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize login form', () => {
    expect(component.loginForm).toBeDefined();
    expect(component.loginForm.get('username')).toBeDefined();
    expect(component.loginForm.get('password')).toBeDefined();
  });

  it('should validate form fields', () => {
    const usernameControl = component.loginForm.get('username');
    const passwordControl = component.loginForm.get('password');

    // Empty validation
    expect(component.loginForm.valid).toBeFalse();

    // Set valid values
    usernameControl?.setValue('admin');
    passwordControl?.setValue('password123');

    expect(component.loginForm.valid).toBeTrue();
  });

  it('should call authService.login on valid form submission', () => {
    const mockResponse = {
      accessToken: 'token',
      refreshToken: 'refresh',
      expiresAt: new Date().toISOString()
    };
    authService.login.and.returnValue(of(mockResponse));

    component.loginForm.patchValue({
      username: 'admin',
      password: 'password123'
    });

    component.onSubmit();

    expect(authService.login).toHaveBeenCalledWith({
      username: 'admin',
      password: 'password123'
    });
  });

  it('should navigate to dashboard on successful login', () => {
    const mockResponse = {
      accessToken: 'token',
      refreshToken: 'refresh',
      expiresAt: new Date().toISOString()
    };
    authService.login.and.returnValue(of(mockResponse));

    component.loginForm.patchValue({
      username: 'admin',
      password: 'password123'
    });

    component.onSubmit();

    expect(router.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('should show error message on login failure', () => {
    authService.login.and.returnValue(
      throwError(() => ({ error: { message: 'Invalid credentials' } }))
    );

    component.loginForm.patchValue({
      username: 'wrong',
      password: 'wrong'
    });

    component.onSubmit();

    expect(component.errorMessage).toBe('Invalid credentials');
    expect(component.loading).toBeFalse();
  });
});
```

### Angular E2E Tests (Cypress)

```typescript
// cypress/e2e/auth/login.cy.ts
describe('Login Flow', () => {
  beforeEach(() => {
    cy.visit('/login');
  });

  it('should display login form', () => {
    cy.get('form').should('exist');
    cy.get('input[formControlName="username"]').should('exist');
    cy.get('input[formControlName="password"]').should('exist');
    cy.get('button[type="submit"]').should('exist');
  });

  it('should show validation errors', () => {
    cy.get('button[type="submit"]').click();
    cy.contains('Username is required').should('be.visible');
    cy.contains('Password is required').should('be.visible');
  });

  it('should login successfully with valid credentials', () => {
    cy.intercept('POST', '**/api/auth/login', {
      statusCode: 200,
      body: {
        accessToken: 'mock.jwt.token',
        refreshToken: 'mock.refresh.token',
        expiresAt: new Date(Date.now() + 900000).toISOString()
      }
    }).as('loginRequest');

    cy.get('input[formControlName="username"]').type('admin');
    cy.get('input[formControlName="password"]').type('password123');
    cy.get('button[type="submit"]').click();

    cy.wait('@loginRequest');
    cy.url().should('include', '/dashboard');
  });

  it('should show error on invalid credentials', () => {
    cy.intercept('POST', '**/api/auth/login', {
      statusCode: 401,
      body: { message: 'Invalid username or password' }
    }).as('loginRequest');

    cy.get('input[formControlName="username"]').type('wrong');
    cy.get('input[formControlName="password"]').type('wrong');
    cy.get('button[type="submit"]').click();

    cy.wait('@loginRequest');
    cy.contains('Invalid username or password').should('be.visible');
  });

  it('should redirect authenticated users', () => {
    cy.window().then((win) => {
      win.sessionStorage.setItem('smp_access_token', 'valid.token');
      win.sessionStorage.setItem('smp_token_expiry', 
        new Date(Date.now() + 900000).toISOString()
      );
    });

    cy.visit('/login');
    cy.url().should('include', '/dashboard');
  });
});

// cypress/e2e/auth/protected-routes.cy.ts
describe('Protected Routes', () => {
  it('should redirect to login when accessing protected route without auth', () => {
    cy.visit('/dashboard');
    cy.url().should('include', '/login');
    cy.url().should('include', 'returnUrl=%2Fdashboard');
  });

  it('should allow access to protected route when authenticated', () => {
    cy.window().then((win) => {
      win.sessionStorage.setItem('smp_access_token', 'valid.token');
      win.sessionStorage.setItem('smp_token_expiry', 
        new Date(Date.now() + 900000).toISOString()
      );
    });

    cy.visit('/dashboard');
    cy.url().should('include', '/dashboard');
  });

  it('should logout and clear session', () => {
    cy.window().then((win) => {
      win.sessionStorage.setItem('smp_access_token', 'valid.token');
    });

    cy.visit('/dashboard');
    cy.contains('Logout').click();

    cy.url().should('include', '/login');
    cy.window().then((win) => {
      expect(win.sessionStorage.getItem('smp_access_token')).to.be.null;
    });
  });
});
```

## Troubleshooting

### Common Issues

**Issue:** `JWT signing key too short` error

**Solution:** Generate a proper key:
```bash
# Generate 256-bit key (Base64)
openssl rand -base64 32
```

---

**Issue:** `401 Unauthorized` on all protected endpoints

**Solution:** Check:
1. Token is being sent in `Authorization: Bearer {token}` header
2. JWT middleware is registered before authorization
3. Token hasn't expired
4. Signing key matches in configuration

---

**Issue:** Refresh token always returns "Invalid or expired"

**Solution:** Verify:
1. Token exists in database
2. Token is not revoked (`is_revoked = false`)
3. Token hasn't expired (`expires_at > NOW()`)
4. User is still active

## Performance Optimization

### Caching Strategies

```csharp
// Cache user data to reduce database queries
services.AddMemoryCache();
services.AddScoped<IAuthService, CachedAuthService>();

public class CachedAuthService : IAuthService
{
    private readonly IAuthService _innerService;
    private readonly IMemoryCache _cache;

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var cacheKey = $"user:{request.Username}";
        
        if (!_cache.TryGetValue(cacheKey, out User user))
        {
            var response = await _innerService.LoginAsync(request);
            _cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
            return response;
        }
        
        return await _innerService.LoginAsync(request);
    }
}
```

## Monitoring & Logging

```csharp
public async Task<LoginResponse> LoginAsync(LoginRequest request)
{
    _logger.LogInformation("Login attempt for user: {Username}", request.Username);
    
    try
    {
        var response = await _authService.LoginAsync(request);
        _logger.LogInformation("Login successful for user: {Username}", request.Username);
        return response;
    }
    catch (UnauthorizedAccessException ex)
    {
        _logger.LogWarning("Login failed for user: {Username}. Reason: {Reason}", 
            request.Username, ex.Message);
        throw;
    }
}
```

## Quick Start Guide

### Backend Setup (.NET 10 API)

1. **Clone Repository:**
```bash
git clone https://github.com/AnandSelvam04/SuperMarketPOS.Api.git
cd SuperMarketPOS.Api
```

2. **Configure Database:**
```bash
# Update connection string in appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=supermarket_pos;Username=postgres;Password=YourPassword"
  }
}
```

3. **Generate JWT Secret:**
```bash
# PowerShell
$bytes = New-Object Byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)

# Or use online: https://generate-random.org/api-token-generator?count=1&length=64
```

4. **Run Migrations (if applicable):**
```bash
dotnet ef database update
```

5. **Run API:**
```bash
dotnet run --project SuperMarketPOS.Api
# API will run on https://localhost:7001
```

### Frontend Setup (Angular)

1. **Create Angular Project:**
```bash
ng new supermarket-pos-client
cd supermarket-pos-client
```

2. **Install Dependencies:**
```bash
npm install
```

3. **Create Project Structure:**
```bash
# Create core module structure
ng generate module core
ng generate service core/services/auth
ng generate service core/services/token-storage
ng generate guard core/guards/auth
ng generate interceptor core/interceptors/auth

# Create auth feature module
ng generate module features/auth --routing
ng generate component features/auth/login
```

4. **Configure Environment:**
```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiUrl: 'https://localhost:7001/api'
};
```

5. **Copy Implementation Files:**
- Copy all Angular implementation code from this README
- Update API endpoints in `api.constants.ts`
- Configure interceptors in `app.module.ts`

6. **Run Angular App:**
```bash
ng serve
# App will run on http://localhost:4200
```

7. **Test Login:**
- Navigate to `http://localhost:4200/login`
- Use test credentials to login
- Verify token storage and automatic refresh

## Deployment

### Backend Deployment (.NET API)

**Docker:**
```dockerfile
# Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SuperMarketPOS.Api/SuperMarketPOS.Api.csproj", "SuperMarketPOS.Api/"]
RUN dotnet restore "SuperMarketPOS.Api/SuperMarketPOS.Api.csproj"
COPY . .
WORKDIR "/src/SuperMarketPOS.Api"
RUN dotnet build "SuperMarketPOS.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SuperMarketPOS.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SuperMarketPOS.Api.dll"]
```

```bash
# Build and run
docker build -t supermarketpos-api .
docker run -p 8080:80 -p 8443:443 supermarketpos-api
```

**Azure App Service:**
```bash
# Publish to Azure
az webapp up --name supermarketpos-api --resource-group SuperMarketPOS-RG --runtime "DOTNET|10.0"
```

### Frontend Deployment (Angular)

**Build for Production:**
```bash
ng build --configuration production
# Output in dist/ folder
```

**Deploy to Azure Static Web Apps:**
```bash
# Install Azure CLI
az login
az staticwebapp create \
  --name supermarketpos-client \
  --resource-group SuperMarketPOS-RG \
  --source dist/supermarket-pos-client \
  --location "East US" \
  --branch main \
  --app-location "/" \
  --api-location "" \
  --output-location "dist"
```

**Deploy to Netlify:**
```bash
# Install Netlify CLI
npm install -g netlify-cli

# Deploy
netlify deploy --prod --dir=dist/supermarket-pos-client
```

**Deploy to Vercel:**
```bash
# Install Vercel CLI
npm install -g vercel

# Deploy
vercel --prod
```

**nginx Configuration (for self-hosting):**
```nginx
server {
    listen 80;
    server_name supermarketpos.com;

    root /var/www/supermarket-pos-client;
    index index.html;

    location / {
        try_files $uri $uri/ /index.html;
    }

    location /api {
        proxy_pass https://localhost:7001;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection 'upgrade';
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
    }
}
```

## Troubleshooting

### Common Issues

**Backend Issues:**

**Issue:** `JWT signing key too short` error

**Solution:** Generate a proper key:
```bash
# PowerShell
$bytes = New-Object Byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)

# Bash/Linux
openssl rand -base64 32
```

---

**Issue:** `401 Unauthorized` on all protected endpoints

**Solution:** Check:
1. Token is being sent in `Authorization: Bearer {token}` header
2. JWT middleware is registered before authorization in Program.cs
3. Token hasn't expired
4. Signing key matches in configuration
5. CORS is properly configured for Angular origin

---

**Issue:** Refresh token always returns "Invalid or expired"

**Solution:** Verify:
1. Token exists in database (`auth_refresh_tokens` table)
2. Token is not revoked (`is_revoked = false`)
3. Token hasn't expired (`expires_at > NOW()`)
4. User is still active (`users.is_active = true`)

---

**Frontend Issues:**

**Issue:** CORS errors when calling API

**Solution:** Add CORS policy in `Program.cs`:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

app.UseCors("AngularApp");
```

---

**Issue:** Token not being attached to requests

**Solution:** Verify:
1. `AuthInterceptor` is registered in `app.module.ts`
2. Token is stored properly in `TokenStorageService`
3. `HttpClientModule` is imported
4. Interceptor is added to providers array

---

**Issue:** Infinite redirect loop between login and dashboard

**Solution:** Check:
1. `isTokenExpired()` logic in `TokenStorageService`
2. Token expiry time is correctly stored and parsed
3. `AuthGuard` logic is correct
4. No circular route redirects

---

**Issue:** Token refresh not working automatically

**Solution:** Verify:
1. `startRefreshTokenTimer()` is called after successful login
2. Token expiry buffer is set correctly in environment
3. Refresh endpoint is accessible
4. `RefreshTokenRequest` model matches backend expectations

## Performance Optimization

### Backend Caching

```csharp
// Add caching to reduce database queries
services.AddMemoryCache();
services.AddScoped<IAuthService, CachedAuthService>();

public class CachedAuthService : IAuthService
{
    private readonly IAuthService _innerService;
    private readonly IMemoryCache _cache;

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var cacheKey = $"user:{request.Username}";

        if (!_cache.TryGetValue(cacheKey, out User user))
        {
            var response = await _innerService.LoginAsync(request);
            _cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
            return response;
        }

        return await _innerService.LoginAsync(request);
    }
}
```

### Angular Performance

1. **Lazy Loading:**
```typescript
// app-routing.module.ts
const routes: Routes = [
  {
    path: 'dashboard',
    loadChildren: () => import('./features/dashboard/dashboard.module')
      .then(m => m.DashboardModule)
  }
];
```

2. **OnPush Change Detection:**
```typescript
@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login.component.html'
})
export class LoginComponent { }
```

3. **Optimize Bundle Size:**
```bash
# Analyze bundle
ng build --stats-json
npx webpack-bundle-analyzer dist/stats.json
```

## Monitoring & Logging

### Backend Logging

```csharp
public async Task<LoginResponse> LoginAsync(LoginRequest request)
{
    _logger.LogInformation("Login attempt for user: {Username}", request.Username);

    try
    {
        var response = await _authService.LoginAsync(request);
        _logger.LogInformation("Login successful for user: {Username}", request.Username);
        return response;
    }
    catch (UnauthorizedAccessException ex)
    {
        _logger.LogWarning("Login failed for user: {Username}. Reason: {Reason}", 
            request.Username, ex.Message);
        throw;
    }
}
```

### Angular Logging

```typescript
// Create logging service
@Injectable({ providedIn: 'root' })
export class LoggingService {
  log(message: string, data?: any): void {
    if (!environment.production) {
      console.log(`[LOG] ${message}`, data);
    }
    // Send to backend logging service in production
  }

  error(message: string, error?: any): void {
    console.error(`[ERROR] ${message}`, error);
    // Send to error tracking service (e.g., Sentry, Application Insights)
  }
}

// Use in AuthService
constructor(private logger: LoggingService) {}

login(credentials: LoginRequest): Observable<LoginResponse> {
  this.logger.log('Login attempt', { username: credentials.username });

  return this.http.post<LoginResponse>(...).pipe(
    tap(() => this.logger.log('Login successful')),
    catchError(error => {
      this.logger.error('Login failed', error);
      return throwError(() => error);
    })
  );
}
```

## Resources

### Documentation
- [JWT.io](https://jwt.io/) - JWT Debugger and Documentation
- [RFC 7519](https://tools.ietf.org/html/rfc7519) - JWT Specification
- [OWASP Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [Microsoft Identity Documentation](https://docs.microsoft.com/en-us/aspnet/core/security/)
- [Angular Security Guide](https://angular.io/guide/security)
- [Angular Authentication Guide](https://angular.io/guide/router#preventing-unauthorized-access)

### Tools
- [JWT Debugger](https://jwt.io/) - Decode and verify JWTs
- [Postman](https://www.postman.com/) - API testing
- [Angular DevTools](https://angular.io/guide/devtools) - Angular debugging
- [Cypress](https://www.cypress.io/) - E2E testing
- [Sentry](https://sentry.io/) - Error tracking
- [Application Insights](https://azure.microsoft.com/en-us/services/monitor/) - Azure monitoring

### Packages
- Backend: `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.IdentityModel.Tokens`
- Frontend: `@angular/common/http`, `rxjs`

## Support

For issues or questions:
- Create an issue on [GitHub](https://github.com/AnandSelvam04/SuperMarketPOS.Api)
- Contact the development team
- Check the troubleshooting section above

---

**Last Updated:** January 2025  
**Version:** 2.0.0  
**API:** .NET 10  
**Client:** Angular 17+  
**Maintainer:** SuperMarketPOS Development Team
