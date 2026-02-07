using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Implementation of password management service
    /// Enforces minimum age (24 hours) and maximum age (90 days) policies
    /// </summary>
    public class PasswordManagementService : IPasswordManagementService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PasswordManagementService> _logger;

        // Password age policies
        private const int MinimumPasswordAgeHours = 24;     // Cannot change within 24 hours
        private const int MaximumPasswordAgeDays = 90;      // Must change after 90 days
        private const int PasswordHistoryCount = 2;         // Remember last 2 passwords

        public PasswordManagementService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<PasswordManagementService> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<(bool CanChange, string? Reason)> CanChangePasswordAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return (false, "User not found");
                }

                // Check if password was changed recently (minimum age policy)
                if (user.LastPasswordChangeDate.HasValue)
                {
                    var hoursSinceChange = (DateTime.UtcNow - user.LastPasswordChangeDate.Value).TotalHours;
                    
                    if (hoursSinceChange < MinimumPasswordAgeHours)
                    {
                        var hoursRemaining = Math.Ceiling(MinimumPasswordAgeHours - hoursSinceChange);
                        return (false, $"You cannot change your password for another {hoursRemaining} hour(s). Minimum password age is 24 hours.");
                    }
                }

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} can change password", userId);
                return (false, "An error occurred while checking password change eligibility");
            }
        }

        public async Task<bool> MustChangePasswordAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return false;
                }

                // Check MustChangePassword flag
                if (user.MustChangePassword)
                {
                    return true;
                }

                // Check if password has expired (maximum age policy)
                if (user.PasswordExpiryDate.HasValue && user.PasswordExpiryDate.Value < DateTime.UtcNow)
                {
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} must change password", userId);
                return false;
            }
        }

        public async Task UpdatePasswordChangeDateAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return;
                }

                user.LastPasswordChangeDate = DateTime.UtcNow;
                user.PasswordExpiryDate = DateTime.UtcNow.AddDays(MaximumPasswordAgeDays);
                user.MustChangePassword = false;

                await _userManager.UpdateAsync(user);

                _logger.LogInformation("Updated password change date for user {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating password change date for user {UserId}", userId);
            }
        }

        public async Task<bool> IsPasswordInHistoryAsync(string userId, string newPassword)
        {
            try
            {
                // Get last N password hashes from history
                var passwordHistory = await _context.PasswordHistories
                    .Where(ph => ph.UserId == userId)
                    .OrderByDescending(ph => ph.CreatedDate)
                    .Take(PasswordHistoryCount)
                    .ToListAsync();

                // Check if new password matches any in history
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return false;
                }

                var passwordHasher = new PasswordHasher<ApplicationUser>();

                foreach (var historyEntry in passwordHistory)
                {
                    var result = passwordHasher.VerifyHashedPassword(
                        user,
                        historyEntry.HashedPassword,
                        newPassword
                    );

                    if (result == PasswordVerificationResult.Success || 
                        result == PasswordVerificationResult.SuccessRehashNeeded)
                    {
                        return true; // Password found in history
                    }
                }

                return false; // Password not in history
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking password history for user {UserId}", userId);
                return false;
            }
        }

        public async Task<int?> GetDaysUntilExpiryAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null || !user.PasswordExpiryDate.HasValue)
                {
                    return null;
                }

                var daysUntilExpiry = (user.PasswordExpiryDate.Value - DateTime.UtcNow).Days;
                return daysUntilExpiry > 0 ? daysUntilExpiry : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting days until expiry for user {UserId}", userId);
                return null;
            }
        }

        public async Task<int?> GetDaysSinceLastChangeAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null || !user.LastPasswordChangeDate.HasValue)
                {
                    return null;
                }

                var daysSinceChange = (DateTime.UtcNow - user.LastPasswordChangeDate.Value).Days;
                return daysSinceChange;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting days since last change for user {UserId}", userId);
                return null;
            }
        }
    }
}
