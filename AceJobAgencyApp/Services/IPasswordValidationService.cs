namespace AceJobAgencyApp.Services
{
    public interface IPasswordValidationService
    {
        Task<PasswordValidationResult> ValidatePasswordStrengthAsync(string password);
        Task<bool> CanReusePasswordAsync(string userId, string newPassword);
        Task SavePasswordHistoryAsync(string userId, string hashedPassword);
        Task<bool> CanChangePasswordAsync(string userId);
        PasswordStrengthScore CalculatePasswordStrength(string password);
    }

    public class PasswordValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Suggestions { get; set; } = new();
        public PasswordStrengthScore StrengthScore { get; set; }
    }

    public enum PasswordStrengthScore
    {
        VeryWeak = 0,
        Weak = 1,
        Fair = 2,
        Strong = 3,
        VeryStrong = 4
    }
}
