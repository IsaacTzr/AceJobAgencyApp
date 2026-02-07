using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Implementation of audit logging service
    /// </summary>
    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AuditService> _logger;

        public AuditService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<AuditService> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task LogActivityAsync(string? userId, string action, bool success, string? details = null, string? ipAddress = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    UserId = userId,
                    Action = action,
                    Success = success,
                    Details = details,
                    IpAddress = ipAddress,
                    Timestamp = DateTime.UtcNow
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Audit log created: UserId={UserId}, Action={Action}, Success={Success}, IP={IpAddress}",
                    userId ?? "Anonymous",
                    action,
                    success,
                    ipAddress ?? "Unknown");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create audit log for action: {Action}", action);
            }
        }

        public async Task LogRegistrationAsync(string? userId, bool success, string email, double? recaptchaScore = null, string? ipAddress = null)
        {
            var details = $"Email: {email}";
            if (recaptchaScore.HasValue)
            {
                details += $", reCAPTCHA Score: {recaptchaScore.Value:F2}";
            }

            await LogActivityAsync(userId, "Registration", success, details, ipAddress);

            if (success)
            {
                _logger.LogInformation("User registered successfully: {Email} from {IpAddress}", email, ipAddress ?? "Unknown");
            }
            else
            {
                _logger.LogWarning("Registration failed: {Email} from {IpAddress}", email, ipAddress ?? "Unknown");
            }
        }

        public async Task LogLoginAsync(string? userId, bool success, string email, string? failureReason = null, double? recaptchaScore = null, string? ipAddress = null)
        {
            var details = $"Email: {email}";
            
            if (recaptchaScore.HasValue)
            {
                details += $", reCAPTCHA Score: {recaptchaScore.Value:F2}";
            }

            if (!success && !string.IsNullOrWhiteSpace(failureReason))
            {
                details += $", Reason: {failureReason}";
            }

            await LogActivityAsync(userId, "Login", success, details, ipAddress);

            if (success)
            {
                _logger.LogInformation("User logged in: {Email} from {IpAddress}", email, ipAddress ?? "Unknown");
            }
            else
            {
                _logger.LogWarning("Login failed: {Email}, Reason: {Reason} from {IpAddress}", 
                    email, 
                    failureReason ?? "Unknown", 
                    ipAddress ?? "Unknown");
            }
        }

        public async Task LogLogoutAsync(string userId, string? ipAddress = null)
        {
            await LogActivityAsync(userId, "Logout", true, null, ipAddress);
            _logger.LogInformation("User logged out: {UserId} from {IpAddress}", userId, ipAddress ?? "Unknown");
        }

        public async Task LogPasswordChangeAsync(string userId, bool success, string? ipAddress = null)
        {
            var details = success ? "Password changed successfully" : "Password change failed";
            await LogActivityAsync(userId, "PasswordChange", success, details, ipAddress);
        }

        public async Task LogPasswordResetAsync(string? userId, bool success, string email, string? ipAddress = null)
        {
            var details = $"Email: {email}";
            await LogActivityAsync(userId, "PasswordReset", success, details, ipAddress);
        }

        public async Task LogFailedActionAsync(string? userId, string action, string reason, string? ipAddress = null)
        {
            await LogActivityAsync(userId, action, false, reason, ipAddress);
            _logger.LogWarning("Failed action: {Action}, User: {UserId}, Reason: {Reason}, IP: {IpAddress}",
                action,
                userId ?? "Anonymous",
                reason,
                ipAddress ?? "Unknown");
        }

        public async Task<List<AuditLogDto>> GetUserAuditLogsAsync(string userId, int pageSize = 50, int page = 1)
        {
            try
            {
                var logs = await _context.AuditLogs
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.Timestamp)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(a => new AuditLogDto
                    {
                        Id = a.Id,
                        UserId = a.UserId,
                        Action = a.Action,
                        Details = a.Details,
                        IpAddress = a.IpAddress,
                        Timestamp = a.Timestamp,
                        Success = a.Success
                    })
                    .ToListAsync();

                // Add user email and time since action
                foreach (var log in logs)
                {
                    if (!string.IsNullOrEmpty(log.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(log.UserId);
                        log.UserEmail = user?.Email;
                    }
                    log.TimeSinceAction = GetTimeSince(log.Timestamp);
                }

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve audit logs for user: {UserId}", userId);
                return new List<AuditLogDto>();
            }
        }

        public async Task<List<AuditLogDto>> GetAllAuditLogsAsync(int pageSize = 100, int page = 1)
        {
            try
            {
                var logs = await _context.AuditLogs
                    .OrderByDescending(a => a.Timestamp)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(a => new AuditLogDto
                    {
                        Id = a.Id,
                        UserId = a.UserId,
                        Action = a.Action,
                        Details = a.Details,
                        IpAddress = a.IpAddress,
                        Timestamp = a.Timestamp,
                        Success = a.Success
                    })
                    .ToListAsync();

                // Add user email and time since action
                foreach (var log in logs)
                {
                    if (!string.IsNullOrEmpty(log.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(log.UserId);
                        log.UserEmail = user?.Email;
                    }
                    log.TimeSinceAction = GetTimeSince(log.Timestamp);
                }

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all audit logs");
                return new List<AuditLogDto>();
            }
        }

        public async Task<List<AuditLogDto>> GetRecentFailedLoginsAsync(int count = 50)
        {
            try
            {
                var logs = await _context.AuditLogs
                    .Where(a => a.Action == "Login" && !a.Success)
                    .OrderByDescending(a => a.Timestamp)
                    .Take(count)
                    .Select(a => new AuditLogDto
                    {
                        Id = a.Id,
                        UserId = a.UserId,
                        Action = a.Action,
                        Details = a.Details,
                        IpAddress = a.IpAddress,
                        Timestamp = a.Timestamp,
                        Success = a.Success
                    })
                    .ToListAsync();

                // Add user email and time since action
                foreach (var log in logs)
                {
                    if (!string.IsNullOrEmpty(log.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(log.UserId);
                        log.UserEmail = user?.Email;
                    }
                    log.TimeSinceAction = GetTimeSince(log.Timestamp);
                }

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve recent failed logins");
                return new List<AuditLogDto>();
            }
        }

        /// <summary>
        /// Calculates human-readable time since the action
        /// </summary>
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
            if (timeSpan.TotalDays < 365)
                return $"{(int)(timeSpan.TotalDays / 30)} month{((int)(timeSpan.TotalDays / 30) != 1 ? "s" : "")} ago";
            
            return $"{(int)(timeSpan.TotalDays / 365)} year{((int)(timeSpan.TotalDays / 365) != 1 ? "s" : "")} ago";
        }
    }
}
