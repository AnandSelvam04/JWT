using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using SuperMarketPOS.Core.Exceptions;

namespace SuperMarketPOS.Infrastructure.Middleware
{
    public sealed class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IWebHostEnvironment _env;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IWebHostEnvironment env)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _env = env ?? throw new ArgumentNullException(nameof(env));
        }

        public async Task InvokeAsync(HttpContext httpContext)
        {
            if (httpContext is null) throw new ArgumentNullException(nameof(httpContext));

            try
            {
                await _next(httpContext);
            }
            catch (Exception ex)
            {
                var traceId = httpContext.TraceIdentifier;
                _logger.LogError(ex, "Unhandled exception (TraceId: {TraceId})", traceId);

                // If response already started we can't write a proper error response.
                if (httpContext.Response.HasStarted)
                {
                    _logger.LogWarning("The response has already started, the global exception handler cannot modify the response. TraceId: {TraceId}", traceId);
                    // Re-throw to allow the host to handle the situation (keeps original stack)
                    throw;
                }

                ProblemDetails problem = CreateProblemDetails(ex, httpContext, traceId);

                httpContext.Response.Clear();
                httpContext.Response.StatusCode = problem.Status.GetValueOrDefault((int)HttpStatusCode.InternalServerError);
                httpContext.Response.ContentType = "application/problem+json";

                try
                {
                    var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                    await httpContext.Response.WriteAsJsonAsync(problem, options);
                }
                catch (Exception writeEx)
                {
                    // If writing the response fails, log and rethrow the original exception so host can handle it.
                    _logger.LogError(writeEx, "Failed to write error response (TraceId: {TraceId}). Rethrowing original exception.", traceId);
                    throw;
                }
            }
        }

        private ProblemDetails CreateProblemDetails(Exception ex, HttpContext httpContext, string traceId)
        {
            ProblemDetails problem;
            switch (ex)
            {
                case ValidationProblemException vpex:
                    var validation = new ValidationProblemDetails(vpex.Errors)
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                        Title = "Validation failed",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = vpex.Message,
                        Instance = $"urn:trace:{traceId}"
                    };
                    problem = validation;
                    break;
                case NotFoundException nfex:
                    problem = new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                        Title = "Resource not found",
                        Status = StatusCodes.Status404NotFound,
                        Detail = nfex.Message,
                        Instance = $"urn:trace:{traceId}"
                    };
                    break;
                case ForbiddenException fbex:
                    problem = new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3",
                        Title = "Forbidden",
                        Status = StatusCodes.Status403Forbidden,
                        Detail = fbex.Message,
                        Instance = $"urn:trace:{traceId}"
                    };
                    break;
                case UnauthorizedException uaex:
                    problem = new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                        Title = "Unauthorized",
                        Status = StatusCodes.Status401Unauthorized,
                        Detail = uaex.Message,
                        Instance = $"urn:trace:{traceId}"
                    };
                    break;
                default:
                    problem = new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                        Title = "An unexpected error occurred.",
                        Status = StatusCodes.Status500InternalServerError,
                        Detail = _env.IsDevelopment() ? ex.ToString() : null,
                        Instance = $"urn:trace:{traceId}"
                    };
                    break;
            }

            // Include path for context
            problem.Extensions["path"] = httpContext.Request.Path.Value ?? string.Empty;
            return problem;
        }
    }
}
