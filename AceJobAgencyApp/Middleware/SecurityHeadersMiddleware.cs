namespace AceJobAgencyApp.Middleware
{
    /// <summary>
    /// Middleware to add security headers to all responses
    /// Implements Content Security Policy (CSP), X-Frame-Options, and other security headers
    /// </summary>
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SecurityHeadersMiddleware> _logger;

        public SecurityHeadersMiddleware(
            RequestDelegate next,
            ILogger<SecurityHeadersMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Content Security Policy (CSP)
            // Restricts sources of content to prevent XSS attacks
            context.Response.Headers.Append("Content-Security-Policy",
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://www.google.com https://www.gstatic.com https://www.recaptcha.net https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
                "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
                "img-src 'self' data: https:; " +
                "font-src 'self' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
                "connect-src 'self' https://www.google.com https://www.recaptcha.net; " +
                "frame-src 'self' https://www.google.com https://www.recaptcha.net https://www.gstatic.com; " +
                "frame-ancestors 'none'; " +
                "base-uri 'self'; " +
                "form-action 'self';");

            // X-Content-Type-Options
            // Prevents MIME type sniffing
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

            // X-Frame-Options
            // Prevents clickjacking attacks
            context.Response.Headers.Append("X-Frame-Options", "DENY");

            // X-XSS-Protection
            // Enables XSS filter in older browsers
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

            // Referrer-Policy
            // Controls how much referrer information is sent
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

            // Permissions-Policy (formerly Feature-Policy)
            // Disables unnecessary browser features
            context.Response.Headers.Append("Permissions-Policy",
                "accelerometer=(), " +
                "camera=(), " +
                "geolocation=(), " +
                "gyroscope=(), " +
                "magnetometer=(), " +
                "microphone=(), " +
                "payment=(), " +
                "usb=()");

            // Remove server header to hide server information
            context.Response.Headers.Remove("Server");
            context.Response.Headers.Remove("X-Powered-By");

            _logger.LogDebug("Security headers added to response for {Path}", context.Request.Path);

            await _next(context);
        }
    }

    /// <summary>
    /// Extension method to add security headers middleware
    /// </summary>
    public static class SecurityHeadersMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<SecurityHeadersMiddleware>();
        }
    }
}
