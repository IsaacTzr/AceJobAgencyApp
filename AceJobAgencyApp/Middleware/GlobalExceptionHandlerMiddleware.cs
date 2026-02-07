using AceJobAgencyApp.Services;
using Microsoft.AspNetCore.Identity;
using AceJobAgencyApp.Models;
using System.Security.Claims;

namespace AceJobAgencyApp.Middleware
{
    /// <summary>
    /// Global exception handler middleware
    /// Catches all unhandled exceptions and logs them
    /// </summary>
    public class GlobalExceptionHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

        public GlobalExceptionHandlerMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IErrorLoggingService errorLoggingService,
            UserManager<ApplicationUser> userManager)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred");

                // Get user ID if authenticated
                string? userId = null;
                if (context.User.Identity?.IsAuthenticated == true)
                {
                    var user = await userManager.GetUserAsync(context.User);
                    userId = user?.Id;
                }

                // Log error to database
                try
                {
                    await errorLoggingService.LogErrorAsync(ex, context, userId, 500);
                }
                catch
                {
                    // Ignore logging errors to prevent infinite loop
                }

                // Only redirect if response hasn't started
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = 500;
                    context.Response.Redirect("/Error/500");
                }
            }
        }
    }

    /// <summary>
    /// Extension method to add global exception handler middleware
    /// </summary>
    public static class GlobalExceptionHandlerMiddlewareExtensions
    {
        public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<GlobalExceptionHandlerMiddleware>();
        }
    }
}
