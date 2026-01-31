using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SuperMarketPOS.Core.DTOs.Auth;
using SuperMarketPOS.Core.Exceptions;
using SuperMarketPOS.Core.Interfaces;
using SuperMarketPOS.Infrastructure.Persistence;
using SuperMarketPOS.Model.Auth;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SuperMarketPOS.Infrastructure.Services
{
    public sealed class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly PasswordHasher<User> _hasher = new();
        private readonly JsonWebTokenHandler _tokenHandler = new();

        public AuthService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest request)
        {
            // 1 Find active user
            var user = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Username == request.Username &&
                    u.IsActive);

            if (user is null)
                throw new UnauthorizedException("Invalid username or password");

            // 2️ Verify password (HASHED)
            var result = _hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

            if (result == PasswordVerificationResult.Failed)
                throw new UnauthorizedException("Invalid username or password");

            // 3️ Create access token
            var accessToken = GenerateJwtToken(user, out DateTime expiresAt);

            // 4️ Create refresh token
            var refreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow
            };

            _db.RefreshTokens.Add(refreshToken);
            await _db.SaveChangesAsync();

            // 5️ Return response
            return new LoginResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Token,
                ExpiresAt = expiresAt
            };
        }

        private string GenerateJwtToken(User user, out DateTime expiresAt)
        {
            string issuer = _config["Jwt:Issuer"] ?? "SuperMarketPOS";
            string audience = _config["Jwt:Audience"] ?? "SuperMarketPOSUsers";
            string secret = _config["Jwt:Secret"] ?? _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT secret not configured (Jwt:Secret or Jwt:Key)");

            byte[] keyBytes;
            try { keyBytes = Convert.FromBase64String(secret); }
            catch { keyBytes = Encoding.UTF8.GetBytes(secret); }
            if (keyBytes.Length * 8 <= 256)
                throw new InvalidOperationException($"JWT signing key too short: {keyBytes.Length * 8} bits. Provide >256 bits.");

            //var key = Encoding.UTF8.GetBytes(keyBytes);
            var key = new SymmetricSecurityKey(keyBytes);

            expiresAt = DateTime.UtcNow.AddMinutes(
                int.Parse(_config["Jwt:ExpiryMinutes"]!)
            );

            var claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Name] = user.Username,
                [ClaimTypes.Role] = user.RoleId.ToString(),
                [ClaimTypes.Name] = user.Username,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"],
                Claims = claims,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256)
            };

                return _tokenHandler.CreateToken(tokenDescriptor);
            }

        public async Task<LoginResponse> RefreshAsync(RefreshTokenRequest request)
        {
            // 1️⃣ Find valid refresh token
            var storedToken = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt =>
                    rt.Token == request.RefreshToken &&
                    !rt.IsRevoked &&
                    rt.ExpiresAt > DateTime.UtcNow);

            if (storedToken is null)
                throw new UnauthorizedException("Invalid or expired refresh token");

            // 2️⃣ Find the user
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == storedToken.UserId && u.IsActive);

            if (user is null)
                throw new UnauthorizedException("User not found or inactive");

            // 3️⃣ Revoke old refresh token
            storedToken.IsRevoked = true;

            // 4️⃣ Generate new access token
            var accessToken = GenerateJwtToken(user, out DateTime expiresAt);

            // 5️⃣ Generate new refresh token
            var newRefreshToken = new RefreshToken
            {
                UserId = user.Id,
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow
            };

            _db.RefreshTokens.Add(newRefreshToken);
            await _db.SaveChangesAsync();

            // 6️⃣ Return new tokens
            return new LoginResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken.Token,
                ExpiresAt = expiresAt
            };
        }

        public async Task RevokeRefreshTokenAsync(RefreshTokenRequest request)
        {
            // Find the refresh token
            var token = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

            if (token is null)
                throw new UnauthorizedException("Invalid refresh token");

            // Revoke the token
            token.IsRevoked = true;
            await _db.SaveChangesAsync();
        }
    }
}
