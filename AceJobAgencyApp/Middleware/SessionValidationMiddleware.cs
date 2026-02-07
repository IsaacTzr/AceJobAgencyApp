using AceJobAgencyApp.Services;
using Microsoft.AspNetCore.Identity;
using AceJobAgencyApp.Models;

namespace AceJobAgencyApp.Middleware
{
    /// <summary>
    /// Middleware to validate user sessions on each request
    /// </summary>
    public class SessionValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SessionValidationMiddleware> _logger;

        public SessionValidationMiddleware(
            RequestDelegate next,
            ILogger<SessionValidationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(
            HttpContext context,
            ISessionManagementService sessionService,
            SignInManager<ApplicationUser> signInManager)
        {
            // Only validate for authenticated users
            if (context.User.Identity?.IsAuthenticated == true)
            {
                // Get session ID from HTTP session
                var sessionId = context.Session.GetString("SessionId");

                if (!string.IsNullOrEmpty(sessionId))
                {
                    // Validate session
                    var isValid = await sessionService.IsSessionValidAsync(sessionId);

                    if (!isValid)
                    {
                        _logger.LogWarning("Invalid or expired session {SessionId}, signing out user", sessionId);

                        // Sign out the user
                        await signInManager.SignOutAsync();
                        
                        // Clear session
                        context.Session.Clear();

                        // Redirect to login with timeout message
                        context.Response.Redirect("/Identity/Account/Login?sessionExpired=true");
                        return;
                    }

                    // Update session activity
                    await sessionService.UpdateSessionActivityAsync(sessionId);
                }
            }

            await _next(context);
        }
    }

    /// <summary>
    /// Extension method to add session validation middleware
    /// </summary>
    public static class SessionValidationMiddlewareExtensions
    {
        public static IApplicationBuilder UseSessionValidation(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<SessionValidationMiddleware>();
        }
    }
}
