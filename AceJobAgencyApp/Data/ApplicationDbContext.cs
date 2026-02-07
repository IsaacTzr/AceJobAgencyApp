using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<PasswordHistory> PasswordHistories { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }
        public DbSet<ErrorLog> ErrorLogs { get; set; }
    }

    // Password History table for tracking password reuse
    public class PasswordHistory
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string HashedPassword { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public ApplicationUser User { get; set; } = null!;
    }

    // Audit Log table for tracking user activities
    public class AuditLog
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public DateTime Timestamp { get; set; }
        public bool Success { get; set; }
    }

    // User Session table for tracking active sessions
    public class UserSession
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastAccessedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsActive { get; set; }
        public ApplicationUser User { get; set; } = null!;
    }

    // Error Log table for tracking application errors
    public class ErrorLog
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? ExceptionType { get; set; }
        public string? ExceptionMessage { get; set; }
        public string? StackTrace { get; set; }
        public string? RequestPath { get; set; }
        public string? RequestMethod { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public DateTime Timestamp { get; set; }
        public int StatusCode { get; set; }
    }
}
