namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for session management service
    /// Tracks active user sessions and detects concurrent logins
    /// </summary>
    public interface ISessionManagementService
    {
        /// <summary>
        /// Creates a new session for a user
        /// </summary>
        Task<string> CreateSessionAsync(string userId, string ipAddress, string userAgent);

        /// <summary>
        /// Updates the last accessed time for a session
        /// </summary>
        Task UpdateSessionActivityAsync(string sessionId);

        /// <summary>
        /// Terminates a specific session
        /// </summary>
        Task TerminateSessionAsync(string sessionId);

        /// <summary>
        /// Terminates all sessions for a user except the current one
        /// </summary>
        Task TerminateOtherSessionsAsync(string userId, string currentSessionId);

        /// <summary>
        /// Terminates all sessions for a user (useful for security incidents)
        /// </summary>
        Task TerminateAllUserSessionsAsync(string userId);

        /// <summary>
        /// Validates if a session is still active and not expired
        /// </summary>
        Task<bool> IsSessionValidAsync(string sessionId);

        /// <summary>
        /// Gets all active sessions for a user
        /// </summary>
        Task<List<UserSessionDto>> GetActiveSessionsAsync(string userId);

        /// <summary>
        /// Checks if user has multiple active sessions (concurrent logins)
        /// </summary>
        Task<bool> HasConcurrentSessionsAsync(string userId, string currentSessionId);

        /// <summary>
        /// Cleans up expired sessions from database
        /// </summary>
        Task CleanupExpiredSessionsAsync();

        /// <summary>
        /// Gets session information by session ID
        /// </summary>
        Task<UserSessionDto?> GetSessionInfoAsync(string sessionId);
    }

    /// <summary>
    /// Data transfer object for user session information
    /// </summary>
    public class UserSessionDto
    {
        public int Id { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastAccessedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsActive { get; set; }
        public bool IsCurrent { get; set; }
        public string Browser { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public string TimeSinceCreated { get; set; } = string.Empty;
        public string TimeSinceLastAccess { get; set; } = string.Empty;
    }
}
