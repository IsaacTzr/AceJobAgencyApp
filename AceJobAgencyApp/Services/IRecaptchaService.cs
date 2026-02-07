namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for Google reCAPTCHA v3 verification service
    /// </summary>
    public interface IRecaptchaService
    {
        /// <summary>
        /// Verifies a reCAPTCHA token with Google's API
        /// </summary>
        /// <param name="token">The reCAPTCHA token from the client</param>
        /// <returns>Verification result with score and success status</returns>
        Task<RecaptchaVerificationResult> VerifyTokenAsync(string token);

        /// <summary>
        /// Checks if a reCAPTCHA score meets the minimum threshold
        /// </summary>
        /// <param name="score">The score returned from Google (0.0 to 1.0)</param>
        /// <returns>True if score is acceptable, false otherwise</returns>
        bool IsScoreAcceptable(double score);
    }

    /// <summary>
    /// Result of reCAPTCHA verification
    /// </summary>
    public class RecaptchaVerificationResult
    {
        public bool Success { get; set; }
        public double Score { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTime ChallengeTimestamp { get; set; }
        public string Hostname { get; set; } = string.Empty;
        public List<string> ErrorCodes { get; set; } = new List<string>();
    }
}
