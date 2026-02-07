using AceJobAgencyApp.Data;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Implementation of session management service
    /// </summary>
    public class SessionManagementService : ISessionManagementService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<SessionManagementService> _logger;
        private const int SessionTimeoutMinutes = 20;

        public SessionManagementService(
            ApplicationDbContext context,
            ILogger<SessionManagementService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<string> CreateSessionAsync(string userId, string ipAddress, string userAgent)
        {
            try
            {
                var sessionId = Guid.NewGuid().ToString();
                var now = DateTime.UtcNow;

                var session = new UserSession
                {
                    UserId = userId,
                    SessionId = sessionId,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    CreatedAt = now,
                    LastAccessedAt = now,
                    ExpiresAt = now.AddMinutes(SessionTimeoutMinutes),
                    IsActive = true
                };

                _context.UserSessions.Add(session);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Session created for user {UserId} from {IpAddress}", userId, ipAddress);
                return sessionId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating session for user {UserId}", userId);
                throw;
            }
        }

        public async Task UpdateSessionActivityAsync(string sessionId)
        {
            try
            {
                var session = await _context.UserSessions
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId && s.IsActive);

                if (session != null)
                {
                    session.LastAccessedAt = DateTime.UtcNow;
                    session.ExpiresAt = DateTime.UtcNow.AddMinutes(SessionTimeoutMinutes);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating session activity for {SessionId}", sessionId);
            }
        }

        public async Task TerminateSessionAsync(string sessionId)
        {
            try
            {
                var session = await _context.UserSessions
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId);

                if (session != null)
                {
                    session.IsActive = false;
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Session {SessionId} terminated", sessionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error terminating session {SessionId}", sessionId);
            }
        }

        public async Task TerminateOtherSessionsAsync(string userId, string currentSessionId)
        {
            try
            {
                var otherSessions = await _context.UserSessions
                    .Where(s => s.UserId == userId && s.SessionId != currentSessionId && s.IsActive)
                    .ToListAsync();

                foreach (var session in otherSessions)
                {
                    session.IsActive = false;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Terminated {Count} other sessions for user {UserId}", 
                    otherSessions.Count, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error terminating other sessions for user {UserId}", userId);
            }
        }

        public async Task TerminateAllUserSessionsAsync(string userId)
        {
            try
            {
                var sessions = await _context.UserSessions
                    .Where(s => s.UserId == userId && s.IsActive)
                    .ToListAsync();

                foreach (var session in sessions)
                {
                    session.IsActive = false;
                }

                await _context.SaveChangesAsync();
                _logger.LogWarning("All sessions terminated for user {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error terminating all sessions for user {UserId}", userId);
            }
        }

        public async Task<bool> IsSessionValidAsync(string sessionId)
        {
            try
            {
                var session = await _context.UserSessions
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId);

                if (session == null)
                {
                    return false;
                }

                if (!session.IsActive)
                {
                    _logger.LogWarning("Session {SessionId} is inactive", sessionId);
                    return false;
                }

                if (session.ExpiresAt < DateTime.UtcNow)
                {
                    _logger.LogWarning("Session {SessionId} has expired", sessionId);
                    session.IsActive = false;
                    await _context.SaveChangesAsync();
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating session {SessionId}", sessionId);
                return false;
            }
        }

        public async Task<List<UserSessionDto>> GetActiveSessionsAsync(string userId)
        {
            try
            {
                var sessions = await _context.UserSessions
                    .Where(s => s.UserId == userId && s.IsActive)
                    .OrderByDescending(s => s.LastAccessedAt)
                    .ToListAsync();

                return sessions.Select(s => new UserSessionDto
                {
                    Id = s.Id,
                    SessionId = s.SessionId,
                    IpAddress = s.IpAddress,
                    UserAgent = s.UserAgent,
                    CreatedAt = s.CreatedAt,
                    LastAccessedAt = s.LastAccessedAt,
                    ExpiresAt = s.ExpiresAt,
                    IsActive = s.IsActive,
                    Browser = ParseBrowser(s.UserAgent),
                    Platform = ParsePlatform(s.UserAgent),
                    TimeSinceCreated = GetTimeSince(s.CreatedAt),
                    TimeSinceLastAccess = GetTimeSince(s.LastAccessedAt)
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active sessions for user {UserId}", userId);
                return new List<UserSessionDto>();
            }
        }

        public async Task<bool> HasConcurrentSessionsAsync(string userId, string currentSessionId)
        {
            try
            {
                var count = await _context.UserSessions
                    .CountAsync(s => s.UserId == userId && 
                                     s.SessionId != currentSessionId && 
                                     s.IsActive);

                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking concurrent sessions for user {UserId}", userId);
                return false;
            }
        }

        public async Task CleanupExpiredSessionsAsync()
        {
            try
            {
                var expiredSessions = await _context.UserSessions
                    .Where(s => s.IsActive && s.ExpiresAt < DateTime.UtcNow)
                    .ToListAsync();

                foreach (var session in expiredSessions)
                {
                    session.IsActive = false;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Cleaned up {Count} expired sessions", expiredSessions.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up expired sessions");
            }
        }

        public async Task<UserSessionDto?> GetSessionInfoAsync(string sessionId)
        {
            try
            {
                var session = await _context.UserSessions
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId);

                if (session == null)
                {
                    return null;
                }

                return new UserSessionDto
                {
                    Id = session.Id,
                    SessionId = session.SessionId,
                    IpAddress = session.IpAddress,
                    UserAgent = session.UserAgent,
                    CreatedAt = session.CreatedAt,
                    LastAccessedAt = session.LastAccessedAt,
                    ExpiresAt = session.ExpiresAt,
                    IsActive = session.IsActive,
                    Browser = ParseBrowser(session.UserAgent),
                    Platform = ParsePlatform(session.UserAgent),
                    TimeSinceCreated = GetTimeSince(session.CreatedAt),
                    TimeSinceLastAccess = GetTimeSince(session.LastAccessedAt)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting session info for {SessionId}", sessionId);
                return null;
            }
        }

        private string ParseBrowser(string? userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
                return "Unknown";

            if (userAgent.Contains("Edg/"))
                return "Microsoft Edge";
            if (userAgent.Contains("Chrome/"))
                return "Google Chrome";
            if (userAgent.Contains("Firefox/"))
                return "Mozilla Firefox";
            if (userAgent.Contains("Safari/") && !userAgent.Contains("Chrome"))
                return "Apple Safari";
            if (userAgent.Contains("OPR/"))
                return "Opera";

            return "Unknown";
        }

        private string ParsePlatform(string? userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
                return "Unknown";

            if (userAgent.Contains("Windows"))
                return "Windows";
            if (userAgent.Contains("Mac OS X"))
                return "macOS";
            if (userAgent.Contains("Linux"))
                return "Linux";
            if (userAgent.Contains("Android"))
                return "Android";
            if (userAgent.Contains("iPhone") || userAgent.Contains("iPad"))
                return "iOS";

            return "Unknown";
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
