using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace AceJobAgencyApp.Services
{
    public class PasswordValidationService : IPasswordValidationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private const int MinimumPasswordLength = 12;
        private const int PasswordHistoryCount = 2;
        private const int MinimumPasswordAgeMinutes = 1440; // 24 hours
        private const int MaximumPasswordAgeDays = 90;

        public PasswordValidationService(
            ApplicationDbContext context,
            IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<PasswordValidationResult> ValidatePasswordStrengthAsync(string password)
        {
            var result = new PasswordValidationResult
            {
                IsValid = true,
                StrengthScore = CalculatePasswordStrength(password)
            };

            // Check minimum length
            if (password.Length < MinimumPasswordLength)
            {
                result.IsValid = false;
                result.Errors.Add($"Password must be at least {MinimumPasswordLength} characters long.");
            }

            // Check for uppercase
            if (!Regex.IsMatch(password, @"[A-Z]"))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one uppercase letter (A-Z).");
            }

            // Check for lowercase
            if (!Regex.IsMatch(password, @"[a-z]"))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one lowercase letter (a-z).");
            }

            // Check for digit
            if (!Regex.IsMatch(password, @"[0-9]"))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one number (0-9).");
            }

            // Check for special character
            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>/?]"))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one special character (!@#$%^&*()_+-=[]{}..etc).");
            }

            // Check for common patterns
            if (HasCommonPatterns(password))
            {
                result.Suggestions.Add("Avoid common patterns like '123', 'abc', 'qwerty', or repeated characters.");
            }

            // Provide strength feedback
            result.Suggestions.AddRange(GetStrengthSuggestions(password, result.StrengthScore));

            return await Task.FromResult(result);
        }

        public PasswordStrengthScore CalculatePasswordStrength(string password)
        {
            int score = 0;

            // Length scoring
            if (password.Length >= 12) score++;
            if (password.Length >= 16) score++;
            if (password.Length >= 20) score++;

            // Complexity scoring
            if (Regex.IsMatch(password, @"[A-Z]")) score++; // Uppercase
            if (Regex.IsMatch(password, @"[a-z]")) score++; // Lowercase
            if (Regex.IsMatch(password, @"[0-9]")) score++; // Numbers
            if (Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>/?]")) score++; // Special chars

            // Variety scoring
            if (password.Distinct().Count() >= password.Length * 0.6) score++; // Character variety

            // Penalize common patterns
            if (HasCommonPatterns(password)) score -= 2;

            // Map score to enum
            return score switch
            {
                <= 2 => PasswordStrengthScore.VeryWeak,
                3 or 4 => PasswordStrengthScore.Weak,
                5 or 6 => PasswordStrengthScore.Fair,
                7 or 8 => PasswordStrengthScore.Strong,
                _ => PasswordStrengthScore.VeryStrong
            };
        }

        public async Task<bool> CanReusePasswordAsync(string userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;

            // Check against current password
            var currentPasswordMatch = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash!, newPassword);
            if (currentPasswordMatch == PasswordVerificationResult.Success)
            {
                return false; // Cannot reuse current password
            }

            // Check against password history
            var passwordHistory = await _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.CreatedDate)
                .Take(PasswordHistoryCount)
                .ToListAsync();

            foreach (var history in passwordHistory)
            {
                var result = _passwordHasher.VerifyHashedPassword(user, history.HashedPassword, newPassword);
                if (result == PasswordVerificationResult.Success)
                {
                    return false; // Password found in history
                }
            }

            return true; // Password can be reused (not in history)
        }

        public async Task SavePasswordHistoryAsync(string userId, string hashedPassword)
        {
            var passwordHistory = new PasswordHistory
            {
                UserId = userId,
                HashedPassword = hashedPassword,
                CreatedDate = DateTime.UtcNow
            };

            _context.PasswordHistories.Add(passwordHistory);
            await _context.SaveChangesAsync();

            // Clean up old history (keep only the last N passwords)
            var oldPasswords = await _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.CreatedDate)
                .Skip(PasswordHistoryCount)
                .ToListAsync();

            if (oldPasswords.Any())
            {
                _context.PasswordHistories.RemoveRange(oldPasswords);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> CanChangePasswordAsync(string userId)
        {
            var lastPasswordChange = await _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.CreatedDate)
                .Select(ph => ph.CreatedDate)
                .FirstOrDefaultAsync();

            if (lastPasswordChange == default(DateTime))
            {
                return true; // First password change
            }

            var minutesSinceLastChange = (DateTime.UtcNow - lastPasswordChange).TotalMinutes;
            return minutesSinceLastChange >= MinimumPasswordAgeMinutes;
        }

        private bool HasCommonPatterns(string password)
        {
            var commonPatterns = new[]
            {
                "123", "234", "345", "456", "567", "678", "789",
                "abc", "bcd", "cde", "def", "efg", "fgh",
                "qwerty", "asdf", "zxcv",
                "password", "pass", "admin"
            };

            var lowerPassword = password.ToLower();
            foreach (var pattern in commonPatterns)
            {
                if (lowerPassword.Contains(pattern))
                {
                    return true;
                }
            }

            // Check for repeated characters (e.g., "aaa", "111")
            if (Regex.IsMatch(password, @"(.)\1{2,}"))
            {
                return true;
            }

            return false;
        }

        private List<string> GetStrengthSuggestions(string password, PasswordStrengthScore score)
        {
            var suggestions = new List<string>();

            switch (score)
            {
                case PasswordStrengthScore.VeryWeak:
                    suggestions.Add("?? Your password is very weak. Please add more characters and complexity.");
                    break;
                case PasswordStrengthScore.Weak:
                    suggestions.Add("?? Your password is weak. Consider making it longer and more complex.");
                    break;
                case PasswordStrengthScore.Fair:
                    suggestions.Add("?? Your password is fair. Add more length or variety for better security.");
                    break;
                case PasswordStrengthScore.Strong:
                    suggestions.Add("? Your password is strong. Good job!");
                    break;
                case PasswordStrengthScore.VeryStrong:
                    suggestions.Add("?? Excellent! Your password is very strong.");
                    break;
            }

            if (password.Length < 16)
            {
                suggestions.Add("Tip: Consider using 16+ characters for maximum security.");
            }

            return suggestions;
        }
    }
}
