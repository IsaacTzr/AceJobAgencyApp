using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AceJobAgencyApp.ValidationAttributes
{
    /// <summary>
    /// Custom validation attribute for strong password requirements
    /// Validates: Min 12 chars, Upper/Lower/Numbers/Special characters
    /// </summary>
    public class StrongPasswordAttribute : ValidationAttribute
    {
        private const int MinimumLength = 12;

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return new ValidationResult("Password is required.");
            }

            var password = value.ToString()!;
            var errors = new List<string>();

            // Check length
            if (password.Length < MinimumLength)
            {
                errors.Add($"at least {MinimumLength} characters");
            }

            // Check for uppercase
            if (!Regex.IsMatch(password, @"[A-Z]"))
            {
                errors.Add("one uppercase letter");
            }

            // Check for lowercase
            if (!Regex.IsMatch(password, @"[a-z]"))
            {
                errors.Add("one lowercase letter");
            }

            // Check for digit
            if (!Regex.IsMatch(password, @"[0-9]"))
            {
                errors.Add("one number");
            }

            // Check for special character
            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>/?]"))
            {
                errors.Add("one special character");
            }

            if (errors.Any())
            {
                return new ValidationResult($"Password must contain {string.Join(", ", errors)}.");
            }

            return ValidationResult.Success;
        }
    }

    /// <summary>
    /// Validates that the user is at least 18 years old
    /// </summary>
    public class MinimumAgeAttribute : ValidationAttribute
    {
        private readonly int _minimumAge;

        public MinimumAgeAttribute(int minimumAge)
        {
            _minimumAge = minimumAge;
            ErrorMessage = $"You must be at least {minimumAge} years old.";
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return new ValidationResult("Date of Birth is required.");
            }

            if (value is DateTime dateOfBirth)
            {
                var age = DateTime.Today.Year - dateOfBirth.Year;
                if (dateOfBirth.Date > DateTime.Today.AddYears(-age))
                {
                    age--;
                }

                if (age >= _minimumAge)
                {
                    return ValidationResult.Success;
                }
            }

            return new ValidationResult(ErrorMessage);
        }
    }

    /// <summary>
    /// Validates NRIC format (Singapore National Registration Identity Card)
    /// Format: S/T/F/G followed by 7 digits and a checksum letter
    /// </summary>
    public class NricFormatAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return ValidationResult.Success; // Allow empty for optional fields
            }

            var nric = value.ToString()!.ToUpper().Trim();

            // Check format: First char (S/T/F/G) + 7 digits + checksum letter
            if (!Regex.IsMatch(nric, @"^[STFG]\d{7}[A-Z]$"))
            {
                return new ValidationResult("NRIC must be in format: S/T/F/G followed by 7 digits and a letter (e.g., S1234567A).");
            }

            // Validate checksum (optional - simplified validation)
            if (!ValidateNricChecksum(nric))
            {
                return new ValidationResult("Invalid NRIC checksum. Please verify your NRIC number.");
            }

            return ValidationResult.Success;
        }

        private bool ValidateNricChecksum(string nric)
        {
            // Simplified NRIC checksum validation
            // Full implementation would use official NRIC algorithm
            var weights = new[] { 2, 7, 6, 5, 4, 3, 2 };
            var stArray = "JZIHGFEDCBA".ToCharArray();
            var fgArray = "XWUTRQPNMLK".ToCharArray();

            var type = nric[0];
            var digits = nric.Substring(1, 7);
            var checksum = nric[8];

            var sum = 0;
            for (int i = 0; i < 7; i++)
            {
                sum += int.Parse(digits[i].ToString()) * weights[i];
            }

            var offset = (type == 'T' || type == 'G') ? 4 : 0;
            sum += offset;

            var checksumArray = (type == 'S' || type == 'T') ? stArray : fgArray;
            var expectedChecksum = checksumArray[sum % 11];

            return checksum == expectedChecksum;
        }
    }

    /// <summary>
    /// Validates file extensions for upload
    /// </summary>
    public class AllowedExtensionsAttribute : ValidationAttribute
    {
        private readonly string[] _extensions;

        public AllowedExtensionsAttribute(params string[] extensions)
        {
            _extensions = extensions;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is IFormFile file)
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_extensions.Contains(extension))
                {
                    return new ValidationResult($"Only {string.Join(", ", _extensions)} files are allowed.");
                }
            }

            return ValidationResult.Success;
        }
    }

    /// <summary>
    /// Validates maximum file size for uploads
    /// </summary>
    public class MaxFileSizeAttribute : ValidationAttribute
    {
        private readonly int _maxFileSize;

        public MaxFileSizeAttribute(int maxFileSize)
        {
            _maxFileSize = maxFileSize;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is IFormFile file)
            {
                if (file.Length > _maxFileSize)
                {
                    var maxSizeMB = _maxFileSize / 1024 / 1024;
                    return new ValidationResult($"File size must not exceed {maxSizeMB} MB.");
                }
            }

            return ValidationResult.Success;
        }
    }
}
