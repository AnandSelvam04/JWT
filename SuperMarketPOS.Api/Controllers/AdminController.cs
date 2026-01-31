using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperMarketPOS.Core.Constants;
using SuperMarketPOS.Core.DTOs.User;
using SuperMarketPOS.Core.Interfaces;

namespace SuperMarketPOS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    [Authorize(Roles=Roles.Admin)]
    public class AdminController : ControllerBase
    {
        private readonly IUserManagementService _userManagementService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IUserManagementService userManagementService, ILogger<AdminController> logger)
        {
            _userManagementService = userManagementService;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new user (Admin only)
        /// </summary>
        /// <param name="request">User creation details</param>
        /// <returns>Created user information</returns>
        /// <response code="201">Returns the newly created user</response>
        /// <response code="400">If the request is invalid or username already exists</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the specified role does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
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
                _logger.LogWarning("Create user request validation failed for username: {Username}", request.Username);
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Admin creating user: {Username} with role: {RoleId}", request.Username, request.RoleId);

            var user = await _userManagementService.CreateUserAsync(request);

            _logger.LogInformation("User created successfully: {UserId} - {Username}", user.UserId, user.Username);

            return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, user);
        }

        /// <summary>
        /// Changes a user's password (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <param name="request">Password change request</param>
        /// <returns>Success status</returns>
        /// <response code="200">If password changed successfully</response>
        /// <response code="400">If the request is invalid</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPut("users/{id}/password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ChangePassword(int id, [FromBody] ChangePasswordRequest request)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Change password request validation failed for user: {UserId}", id);
                return BadRequest(ModelState);
            }

            if (id != request.UserId)
            {
                _logger.LogWarning("User ID mismatch: route={RouteId}, body={BodyId}", id, request.UserId);
                return BadRequest(new { Message = "User ID in route and body must match" });
            }

            _logger.LogInformation("Admin changing password for user: {UserId}", id);

            await _userManagementService.ChangePasswordAsync(request);

            _logger.LogInformation("Password changed successfully for user: {UserId}", id);

            return Ok(new { Message = "Password changed successfully. All refresh tokens have been revoked." });
        }

        /// <summary>
        /// Gets all users (Admin only)
        /// </summary>
        /// <returns>List of all users</returns>
        /// <response code="200">Returns the list of users</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpGet("users")]
        [ProducesResponseType(typeof(IEnumerable<UserResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllUsers()
        {
            // Log all incoming headers for debugging
            _logger.LogInformation("=== ALL REQUEST HEADERS ===");
            foreach (var header in Request.Headers)
            {
                _logger.LogInformation("Header: {Key} = {Value}", header.Key, header.Value);
            }
            _logger.LogInformation("=== END HEADERS ===");

            // Debug logging for authentication/authorization
            _logger.LogInformation("=== DEBUG: GetAllUsers called ===");
            _logger.LogInformation("User.Identity.IsAuthenticated: {IsAuthenticated}", User.Identity?.IsAuthenticated);
            _logger.LogInformation("User.Identity.Name: {Name}", User.Identity?.Name);

            // Log all claims
            foreach (var claim in User.Claims)
            {
                _logger.LogInformation("Claim - Type: {Type}, Value: {Value}", claim.Type, claim.Value);
            }

            // Check role explicitly
            var roleClaimType = System.Security.Claims.ClaimTypes.Role;
            var roleClaim = User.FindFirst(roleClaimType);
            _logger.LogInformation("Role Claim Type: {RoleClaimType}", roleClaimType);
            _logger.LogInformation("Role Claim Value: {RoleValue}", roleClaim?.Value ?? "NULL");
            _logger.LogInformation("User.IsInRole('1'): {IsAdmin}", User.IsInRole("1"));
            _logger.LogInformation("User.IsInRole('Admin'): {IsAdminName}", User.IsInRole("Admin"));

            _logger.LogInformation("Admin fetching all users");

            var users = await _userManagementService.GetAllUsersAsync();

            _logger.LogInformation("Retrieved {Count} users", users.Count());

            return Ok(users);
        }

        /// <summary>
        /// Gets a user by ID (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>User information</returns>
        /// <response code="200">Returns the user</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpGet("users/{id}")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetUser(int id)
        {
            _logger.LogInformation("Admin fetching user: {UserId}", id);

            var user = await _userManagementService.GetUserByIdAsync(id);

            return Ok(user);
        }

        /// <summary>
        /// Updates a user (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <param name="request">Update request</param>
        /// <returns>Updated user information</returns>
        /// <response code="200">Returns the updated user</response>
        /// <response code="400">If the request is invalid or username already exists</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user or role does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPut("users/{id}")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Update user request validation failed for user: {UserId}", id);
                return BadRequest(ModelState);
            }

            if (id != request.UserId)
            {
                _logger.LogWarning("User ID mismatch: route={RouteId}, body={BodyId}", id, request.UserId);
                return BadRequest(new { Message = "User ID in route and body must match" });
            }

            _logger.LogInformation("Admin updating user: {UserId}", id);

            var user = await _userManagementService.UpdateUserAsync(request);

            _logger.LogInformation("User {UserId} updated successfully", id);

            return Ok(user);
        }

        /// <summary>
        /// Activates a user (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>Success status</returns>
        /// <response code="200">If user activated successfully</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPut("users/{id}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActivateUser(int id)
        {
            _logger.LogInformation("Admin activating user: {UserId}", id);

            await _userManagementService.ActivateUserAsync(id);

            _logger.LogInformation("User {UserId} activated successfully", id);

            return Ok(new { Message = "User activated successfully" });
        }

        /// <summary>
        /// Deactivates a user (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>Success status</returns>
        /// <response code="200">If user deactivated successfully</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPut("users/{id}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            _logger.LogInformation("Admin deactivating user: {UserId}", id);

            await _userManagementService.DeactivateUserAsync(id);

            _logger.LogInformation("User {UserId} deactivated successfully", id);

            return Ok(new { Message = "User deactivated successfully. All refresh tokens have been revoked." });
        }

        /// <summary>
        /// Deletes a user (Admin only)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>Success status</returns>
        /// <response code="204">If user deleted successfully</response>
        /// <response code="401">If not authenticated</response>
        /// <response code="403">If not admin role</response>
        /// <response code="404">If the user does not exist</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpDelete("users/{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteUser(int id)
        {
            _logger.LogInformation("Admin deleting user: {UserId}", id);

            await _userManagementService.DeleteUserAsync(id);

            _logger.LogInformation("User {UserId} deleted successfully", id);

            return NoContent();
        }
    }
}
