using AceJobAgencyApp.Data;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for error logging service
    /// </summary>
    public interface IErrorLoggingService
    {
        /// <summary>
        /// Logs an exception to the database
        /// </summary>
        Task LogErrorAsync(
            Exception exception,
            HttpContext httpContext,
            string? userId = null,
            int statusCode = 500);

        /// <summary>
        /// Logs a custom error message
        /// </summary>
        Task LogErrorAsync(
            string errorMessage,
            string? requestPath,
            string? requestMethod,
            string? ipAddress,
            string? userId = null,
            int statusCode = 500);

        /// <summary>
        /// Gets recent error logs
        /// </summary>
        Task<List<ErrorLogDto>> GetRecentErrorsAsync(int count = 50);

        /// <summary>
        /// Gets error logs for a specific user
        /// </summary>
        Task<List<ErrorLogDto>> GetUserErrorsAsync(string userId, int count = 50);
    }

    /// <summary>
    /// Data transfer object for error logs
    /// </summary>
    public class ErrorLogDto
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? UserEmail { get; set; }
        public string? ExceptionType { get; set; }
        public string? ExceptionMessage { get; set; }
        public string? RequestPath { get; set; }
        public string? RequestMethod { get; set; }
        public string? IpAddress { get; set; }
        public DateTime Timestamp { get; set; }
        public int StatusCode { get; set; }
        public string TimeSince { get; set; } = string.Empty;
    }
}
