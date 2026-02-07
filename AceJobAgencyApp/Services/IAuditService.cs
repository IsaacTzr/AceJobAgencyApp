namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for audit logging service
    /// Tracks all user activities for security and compliance
    /// </summary>
    public interface IAuditService
    {
        /// <summary>
        /// Logs a user activity to the audit log
        /// </summary>
        /// <param name="userId">User ID (null for anonymous actions like failed login)</param>
        /// <param name="action">Action performed (e.g., "Login", "Registration", "Logout")</param>
        /// <param name="success">Whether the action was successful</param>
        /// <param name="details">Additional details about the action</param>
        /// <param name="ipAddress">IP address of the user</param>
        Task LogActivityAsync(string? userId, string action, bool success, string? details = null, string? ipAddress = null);

        /// <summary>
        /// Logs a registration attempt
        /// </summary>
        Task LogRegistrationAsync(string? userId, bool success, string email, double? recaptchaScore = null, string? ipAddress = null);

        /// <summary>
        /// Logs a login attempt
        /// </summary>
        Task LogLoginAsync(string? userId, bool success, string email, string? failureReason = null, double? recaptchaScore = null, string? ipAddress = null);

        /// <summary>
        /// Logs a logout action
        /// </summary>
        Task LogLogoutAsync(string userId, string? ipAddress = null);

        /// <summary>
        /// Logs a password change
        /// </summary>
        Task LogPasswordChangeAsync(string userId, bool success, string? ipAddress = null);

        /// <summary>
        /// Logs a password reset attempt
        /// </summary>
        Task LogPasswordResetAsync(string? userId, bool success, string email, string? ipAddress = null);

        /// <summary>
        /// Logs a failed action (e.g., account lockout, validation failure)
        /// </summary>
        Task LogFailedActionAsync(string? userId, string action, string reason, string? ipAddress = null);

        /// <summary>
        /// Gets audit logs for a specific user
        /// </summary>
        Task<List<AuditLogDto>> GetUserAuditLogsAsync(string userId, int pageSize = 50, int page = 1);

        /// <summary>
        /// Gets all audit logs (admin function)
        /// </summary>
        Task<List<AuditLogDto>> GetAllAuditLogsAsync(int pageSize = 100, int page = 1);

        /// <summary>
        /// Gets recent failed login attempts
        /// </summary>
        Task<List<AuditLogDto>> GetRecentFailedLoginsAsync(int count = 50);
    }

    /// <summary>
    /// Data transfer object for audit log entries
    /// </summary>
    public class AuditLogDto
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? UserEmail { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public DateTime Timestamp { get; set; }
        public bool Success { get; set; }
        public string TimeSinceAction { get; set; } = string.Empty;
    }
}
