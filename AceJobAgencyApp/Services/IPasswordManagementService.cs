using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for password management service
    /// Handles password age policies and change tracking
    /// </summary>
    public interface IPasswordManagementService
    {
        /// <summary>
        /// Checks if password can be changed (minimum age policy)
        /// </summary>
        Task<(bool CanChange, string? Reason)> CanChangePasswordAsync(string userId);

        /// <summary>
        /// Checks if password must be changed (maximum age policy)
        /// </summary>
        Task<bool> MustChangePasswordAsync(string userId);

        /// <summary>
        /// Updates password change date and expiry
        /// </summary>
        Task UpdatePasswordChangeDateAsync(string userId);

        /// <summary>
        /// Checks password history to prevent reuse
        /// </summary>
        Task<bool> IsPasswordInHistoryAsync(string userId, string newPassword);

        /// <summary>
        /// Gets days until password expires
        /// </summary>
        Task<int?> GetDaysUntilExpiryAsync(string userId);

        /// <summary>
        /// Gets days since last password change
        /// </summary>
        Task<int?> GetDaysSinceLastChangeAsync(string userId);
    }
}
