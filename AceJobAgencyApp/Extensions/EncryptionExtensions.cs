namespace AceJobAgencyApp.Extensions
{
    /// <summary>
    /// Extension methods for displaying encrypted data
    /// </summary>
    public static class EncryptionExtensions
    {
        /// <summary>
        /// Masks NRIC for display (e.g., S****567A)
        /// </summary>
        /// <param name="nric">Full NRIC</param>
        /// <param name="showFirst">Number of first characters to show</param>
        /// <param name="showLast">Number of last characters to show</param>
        /// <returns>Masked NRIC</returns>
        public static string MaskNric(this string nric, int showFirst = 1, int showLast = 4)
        {
            if (string.IsNullOrEmpty(nric) || nric.Length < showFirst + showLast)
            {
                return "****";
            }

            int maskLength = nric.Length - showFirst - showLast;
            string maskedPortion = new string('*', maskLength);

            return nric.Substring(0, showFirst) + maskedPortion + nric.Substring(nric.Length - showLast);
        }

        /// <summary>
        /// Masks email address (e.g., j***@example.com)
        /// </summary>
        public static string MaskEmail(this string email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            {
                return "****";
            }

            var parts = email.Split('@');
            var localPart = parts[0];
            var domain = parts[1];

            if (localPart.Length <= 1)
            {
                return $"*@{domain}";
            }

            return $"{localPart[0]}***@{domain}";
        }

        /// <summary>
        /// Safely displays sensitive data with option to show or hide
        /// </summary>
        public static string DisplaySensitive(this string sensitiveData, bool show = false, Func<string, string>? maskFunction = null)
        {
            if (string.IsNullOrEmpty(sensitiveData))
            {
                return string.Empty;
            }

            if (show)
            {
                return sensitiveData;
            }

            if (maskFunction != null)
            {
                return maskFunction(sensitiveData);
            }

            return "********";
        }
    }
}
