using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SuperMarketPOS.Core.DTOs.User;
using SuperMarketPOS.Core.Exceptions;
using SuperMarketPOS.Core.Interfaces;
using SuperMarketPOS.Infrastructure.Persistence;
using SuperMarketPOS.Model.Auth;

namespace SuperMarketPOS.Infrastructure.Services
{
    public sealed class UserManagementService : IUserManagementService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<UserManagementService> _logger;
        private readonly PasswordHasher<User> _hasher = new();

        public UserManagementService(AppDbContext db, ILogger<UserManagementService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<UserResponse> CreateUserAsync(CreateUserRequest request)
        {
            _logger.LogInformation("Creating user: {Username} with role: {RoleId}", request.Username, request.RoleId);

            // Check if username already exists
            var existingUser = await _db.Users
                .FirstOrDefaultAsync(u => u.Username == request.Username);

            if (existingUser != null)
            {
                _logger.LogWarning("Username {Username} already exists", request.Username);
                throw new ValidationProblemException("Username already exists", new Dictionary<string, string[]>
                {
                    ["Username"] = new[] { "Username is already taken" }
                });
            }

            // Validate role exists
            var roleExists = await _db.Roles.AnyAsync(r => r.Id == request.RoleId);
            if (!roleExists)
            {
                _logger.LogWarning("Role {RoleId} does not exist", request.RoleId);
                throw new NotFoundException("Role", request.RoleId);
            }

            // Create user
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

            _logger.LogInformation("User created successfully: {UserId} - {Username}", user.Id, user.Username);

            return await GetUserByIdAsync(user.Id);
        }

        public async Task<UserResponse> GetUserByIdAsync(int userId)
        {
            _logger.LogDebug("Fetching user: {UserId}", userId);

            var user = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Join(_db.Roles,
                    user => user.RoleId,
                    role => role.Id,
                    (user, role) => new UserResponse
                    {
                        UserId = user.Id,
                        Username = user.Username,
                        RoleId = user.RoleId,
                        RoleName = role.RoleName,
                        IsActive = user.IsActive,
                        CreatedAt = user.CreatedAt
                    })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                throw new NotFoundException("User", userId);
            }

            return user;
        }

        public async Task<IEnumerable<UserResponse>> GetAllUsersAsync()
        {
            _logger.LogInformation("Fetching all users");

            var users = await _db.Users
                .AsNoTracking()
                .Join(_db.Roles,
                    user => user.RoleId,
                    role => role.Id,
                    (user, role) => new UserResponse
                    {
                        UserId = user.Id,
                        Username = user.Username,
                        RoleId = user.RoleId,
                        RoleName = role.RoleName,
                        IsActive = user.IsActive,
                        CreatedAt = user.CreatedAt
                    })
                .OrderBy(u => u.Username)
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} users", users.Count);

            return users;
        }

        public async Task<UserResponse> UpdateUserAsync(UpdateUserRequest request)
        {
            _logger.LogInformation("Updating user: {UserId}", request.UserId);

            var user = await _db.Users.FindAsync(request.UserId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", request.UserId);
                throw new NotFoundException("User", request.UserId);
            }

            // Update username if provided
            if (!string.IsNullOrWhiteSpace(request.Username) && request.Username != user.Username)
            {
                var existingUser = await _db.Users
                    .FirstOrDefaultAsync(u => u.Username == request.Username && u.Id != request.UserId);

                if (existingUser != null)
                {
                    _logger.LogWarning("Username {Username} already exists", request.Username);
                    throw new ValidationProblemException("Username already exists", new Dictionary<string, string[]>
                    {
                        ["Username"] = new[] { "Username is already taken" }
                    });
                }

                user.Username = request.Username;
            }

            // Update role if provided
            if (request.RoleId.HasValue && request.RoleId.Value != user.RoleId)
            {
                var roleExists = await _db.Roles.AnyAsync(r => r.Id == request.RoleId.Value);
                if (!roleExists)
                {
                    _logger.LogWarning("Role {RoleId} does not exist", request.RoleId.Value);
                    throw new NotFoundException("Role", request.RoleId.Value);
                }

                user.RoleId = request.RoleId.Value;
            }

            // Update is_active if provided
            if (request.IsActive.HasValue)
            {
                user.IsActive = request.IsActive.Value;
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("User {UserId} updated successfully", user.Id);

            return await GetUserByIdAsync(user.Id);
        }

        public async Task<bool> ChangePasswordAsync(ChangePasswordRequest request)
        {
            _logger.LogInformation("Changing password for user: {UserId}", request.UserId);

            var user = await _db.Users.FindAsync(request.UserId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", request.UserId);
                throw new NotFoundException("User", request.UserId);
            }

            // Hash and update password
            user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
            await _db.SaveChangesAsync();

            // Revoke all refresh tokens for security
            var refreshTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == request.UserId && !rt.IsRevoked)
                .ToListAsync();

            foreach (var token in refreshTokens)
            {
                token.IsRevoked = true;
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("Password changed successfully for user: {UserId}. All refresh tokens revoked.", request.UserId);

            return true;
        }

        public async Task<bool> DeactivateUserAsync(int userId)
        {
            _logger.LogInformation("Deactivating user: {UserId}", userId);

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                throw new NotFoundException("User", userId);
            }

            user.IsActive = false;
            await _db.SaveChangesAsync();

            // Revoke all refresh tokens
            var refreshTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId && !rt.IsRevoked)
                .ToListAsync();

            foreach (var token in refreshTokens)
            {
                token.IsRevoked = true;
            }

            await _db.SaveChangesAsync();

            _logger.LogInformation("User {UserId} deactivated successfully", userId);

            return true;
        }

        public async Task<bool> ActivateUserAsync(int userId)
        {
            _logger.LogInformation("Activating user: {UserId}", userId);

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                throw new NotFoundException("User", userId);
            }

            user.IsActive = true;
            await _db.SaveChangesAsync();

            _logger.LogInformation("User {UserId} activated successfully", userId);

            return true;
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            _logger.LogInformation("Deleting user: {UserId}", userId);

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                throw new NotFoundException("User", userId);
            }

            // Delete all refresh tokens first
            var refreshTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId)
                .ToListAsync();

            _db.RefreshTokens.RemoveRange(refreshTokens);

            // Delete user
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();

            _logger.LogInformation("User {UserId} deleted successfully", userId);

            return true;
        }
    }
}
