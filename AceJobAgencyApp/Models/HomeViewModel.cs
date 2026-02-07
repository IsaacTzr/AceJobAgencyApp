using AceJobAgencyApp.Services;

namespace AceJobAgencyApp.Models
{
    /// <summary>
    /// View model for the homepage displaying user profile and session information
    /// </summary>
    public class HomeViewModel
    {
        public ApplicationUser User { get; set; } = default!;
        public string? DecryptedNRIC { get; set; }
        public UserSessionDto? CurrentSession { get; set; }
        public List<UserSessionDto> ActiveSessions { get; set; } = new List<UserSessionDto>();
    }
}
