using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperMarketPOS.Core.DTOs.Auth;
using SuperMarketPOS.Core.Exceptions;
using SuperMarketPOS.Core.Interfaces;

namespace SuperMarketPOS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Authenticates a user and returns JWT tokens
        /// </summary>
        /// <param name="request">Login credentials (username and password)</param>
        /// <returns>Login response with access token, refresh token, and expiration</returns>
        /// <response code="200">Returns the JWT tokens if login is successful</response>
        /// <response code="400">If the request is invalid or validation fails</response>
        /// <response code="401">If the credentials are invalid</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Login request validation failed for username: {Username}", request.Username);
                    return BadRequest(ModelState);
                }

                _logger.LogInformation("Login attempt for user: {Username}", request.Username);

                var response = await _authService.LoginAsync(request);

                _logger.LogInformation("Login successful for user: {Username}", request.Username);

                    return Ok(response);
                }
                catch (UnauthorizedException ex)
                {
                    _logger.LogWarning("Login failed for user: {Username}. Reason: {Reason}",
                    request.Username, ex.Message);

                return Unauthorized(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Authentication Failed",
                    Detail = ex.Message,
                    Instance = HttpContext.Request.Path
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during login for user: {Username}", request.Username);

                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred during login. Please try again later.",
                    Instance = HttpContext.Request.Path
                });
            }
        }

        /// <summary>
        /// Refreshes an expired access token using a valid refresh token
        /// </summary>
        /// <param name="request">Refresh token request</param>
        /// <returns>New JWT tokens (access token and refresh token)</returns>
        /// <response code="200">Returns new JWT tokens if refresh is successful</response>
        /// <response code="400">If the request is invalid</response>
        /// <response code="401">If the refresh token is invalid or expired</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Refresh token request validation failed");
                    return BadRequest(ModelState);
                }

                _logger.LogInformation("Token refresh attempt");

                var response = await _authService.RefreshAsync(request);

                _logger.LogInformation("Token refresh successful");

                    return Ok(response);
                }
                catch (UnauthorizedException ex)
                {
                    _logger.LogWarning("Token refresh failed. Reason: {Reason}", ex.Message);

                return Unauthorized(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Token Refresh Failed",
                    Detail = ex.Message,
                    Instance = HttpContext.Request.Path
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during token refresh");

                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred during token refresh. Please try again later.",
                    Instance = HttpContext.Request.Path
                });
            }
        }

        /// <summary>
        /// Logs out the current user by revoking the refresh token
        /// </summary>
        /// <param name="request">Refresh token to revoke</param>
        /// <returns>Success message</returns>
        /// <response code="200">If logout is successful</response>
        /// <response code="400">If the request is invalid</response>
        /// <response code="401">If the user is not authenticated or token is invalid</response>
        /// <response code="500">If an internal server error occurs</response>
        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Logout request validation failed");
                    return BadRequest(ModelState);
                }

                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var username = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;

                _logger.LogInformation("Logout attempt for user: {UserId} ({Username})", userId, username);

                await _authService.RevokeRefreshTokenAsync(request);

                _logger.LogInformation("Logout successful for user: {UserId} ({Username})", userId, username);

                return Ok(new 
                { 
                    message = "Logout successful",
                    username,
                    logoutTime = DateTime.UtcNow
                    });
                }
                catch (UnauthorizedException ex)
                {
                    _logger.LogWarning("Logout failed. Reason: {Reason}", ex.Message);

                return Unauthorized(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Logout Failed",
                    Detail = ex.Message,
                    Instance = HttpContext.Request.Path
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during logout");

                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred during logout.",
                    Instance = HttpContext.Request.Path
                });
            }
        }

        /// <summary>
        /// Validates the current access token
        /// </summary>
        /// <returns>Token validation result</returns>
        /// <response code="200">If the token is valid</response>
        /// <response code="401">If the token is invalid or expired</response>
        [HttpGet("validate")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public IActionResult ValidateToken()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var username = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            _logger.LogInformation("Token validation successful for user: {Username}", username);

            return Ok(new
            {
                isValid = true,
                userId,
                username,
                roleId = role,
                message = "Token is valid"
            });
        }

        /// <summary>
        /// Gets the current authenticated user's information
        /// </summary>
        /// <returns>User information from the JWT token</returns>
        /// <response code="200">Returns the current user information</response>
        /// <response code="401">If the user is not authenticated</response>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public IActionResult GetCurrentUser()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var username = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Unauthorized",
                    Detail = "User information not found in token",
                    Instance = HttpContext.Request.Path
                });
            }

            _logger.LogInformation("User info requested for: {Username}", username);

            return Ok(new
            {
                id = userId,
                username,
                roleId = role
            });
        }
    }
}
