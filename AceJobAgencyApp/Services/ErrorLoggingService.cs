using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Implementation of error logging service
    /// </summary>
    public class ErrorLoggingService : IErrorLoggingService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ErrorLoggingService> _logger;

        public ErrorLoggingService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<ErrorLoggingService> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task LogErrorAsync(
            Exception exception,
            HttpContext httpContext,
            string? userId = null,
            int statusCode = 500)
        {
            try
            {
                var errorLog = new ErrorLog
                {
                    UserId = userId,
                    ExceptionType = exception.GetType().Name,
                    ExceptionMessage = exception.Message,
                    StackTrace = exception.StackTrace,
                    RequestPath = httpContext.Request.Path,
                    RequestMethod = httpContext.Request.Method,
                    IpAddress = GetClientIpAddress(httpContext),
                    UserAgent = httpContext.Request.Headers["User-Agent"].ToString(),
                    Timestamp = DateTime.UtcNow,
                    StatusCode = statusCode
                };

                _context.ErrorLogs.Add(errorLog);
                await _context.SaveChangesAsync();

                _logger.LogError(exception,
                    "Error logged to database: {ExceptionType} at {RequestPath}",
                    exception.GetType().Name,
                    httpContext.Request.Path);
            }
            catch (Exception ex)
            {
                // If we can't log to database, at least log to console
                _logger.LogError(ex, "Failed to log error to database");
            }
        }

        public async Task LogErrorAsync(
            string errorMessage,
            string? requestPath,
            string? requestMethod,
            string? ipAddress,
            string? userId = null,
            int statusCode = 500)
        {
            try
            {
                var errorLog = new ErrorLog
                {
                    UserId = userId,
                    ExceptionType = "CustomError",
                    ExceptionMessage = errorMessage,
                    StackTrace = null,
                    RequestPath = requestPath,
                    RequestMethod = requestMethod,
                    IpAddress = ipAddress,
                    UserAgent = null,
                    Timestamp = DateTime.UtcNow,
                    StatusCode = statusCode
                };

                _context.ErrorLogs.Add(errorLog);
                await _context.SaveChangesAsync();

                _logger.LogError("Custom error logged: {ErrorMessage} at {RequestPath}", errorMessage, requestPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log custom error to database");
            }
        }

        public async Task<List<ErrorLogDto>> GetRecentErrorsAsync(int count = 50)
        {
            try
            {
                var errors = await _context.ErrorLogs
                    .OrderByDescending(e => e.Timestamp)
                    .Take(count)
                    .Select(e => new ErrorLogDto
                    {
                        Id = e.Id,
                        UserId = e.UserId,
                        ExceptionType = e.ExceptionType,
                        ExceptionMessage = e.ExceptionMessage,
                        RequestPath = e.RequestPath,
                        RequestMethod = e.RequestMethod,
                        IpAddress = e.IpAddress,
                        Timestamp = e.Timestamp,
                        StatusCode = e.StatusCode
                    })
                    .ToListAsync();

                // Add user emails and time since
                foreach (var error in errors)
                {
                    if (!string.IsNullOrEmpty(error.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(error.UserId);
                        error.UserEmail = user?.Email;
                    }
                    error.TimeSince = GetTimeSince(error.Timestamp);
                }

                return errors;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve recent errors");
                return new List<ErrorLogDto>();
            }
        }

        public async Task<List<ErrorLogDto>> GetUserErrorsAsync(string userId, int count = 50)
        {
            try
            {
                var errors = await _context.ErrorLogs
                    .Where(e => e.UserId == userId)
                    .OrderByDescending(e => e.Timestamp)
                    .Take(count)
                    .Select(e => new ErrorLogDto
                    {
                        Id = e.Id,
                        UserId = e.UserId,
                        ExceptionType = e.ExceptionType,
                        ExceptionMessage = e.ExceptionMessage,
                        RequestPath = e.RequestPath,
                        RequestMethod = e.RequestMethod,
                        IpAddress = e.IpAddress,
                        Timestamp = e.Timestamp,
                        StatusCode = e.StatusCode
                    })
                    .ToListAsync();

                // Add user email and time since
                var user = await _userManager.FindByIdAsync(userId);
                foreach (var error in errors)
                {
                    error.UserEmail = user?.Email;
                    error.TimeSince = GetTimeSince(error.Timestamp);
                }

                return errors;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve user errors for {UserId}", userId);
                return new List<ErrorLogDto>();
            }
        }

        private string GetClientIpAddress(HttpContext context)
        {
            try
            {
                // Check for X-Forwarded-For header (if behind proxy)
                var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
                if (!string.IsNullOrEmpty(forwardedFor))
                {
                    return forwardedFor.Split(',')[0].Trim();
                }

                // Check for X-Real-IP header
                var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
                if (!string.IsNullOrEmpty(realIp))
                {
                    return realIp.Trim();
                }

                // Fall back to RemoteIpAddress
                var remoteIp = context.Connection.RemoteIpAddress;
                if (remoteIp != null)
                {
                    if (remoteIp.ToString() == "::1")
                    {
                        return "127.0.0.1";
                    }
                    return remoteIp.ToString();
                }

                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetTimeSince(DateTime timestamp)
        {
            var timeSpan = DateTime.UtcNow - timestamp;

            if (timeSpan.TotalMinutes < 1)
                return "Just now";
            if (timeSpan.TotalMinutes < 60)
                return $"{(int)timeSpan.TotalMinutes} minute{((int)timeSpan.TotalMinutes != 1 ? "s" : "")} ago";
            if (timeSpan.TotalHours < 24)
                return $"{(int)timeSpan.TotalHours} hour{((int)timeSpan.TotalHours != 1 ? "s" : "")} ago";
            if (timeSpan.TotalDays < 30)
                return $"{(int)timeSpan.TotalDays} day{((int)timeSpan.TotalDays != 1 ? "s" : "")} ago";

            return timestamp.ToString("MMM dd, yyyy");
        }
    }
}
