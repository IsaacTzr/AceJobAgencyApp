using System.Text.Json;
using System.Text.Json.Serialization;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Implementation of Google reCAPTCHA v3 verification service
    /// </summary>
    public class RecaptchaService : IRecaptchaService
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<RecaptchaService> _logger;
        private const string GoogleRecaptchaVerifyUrl = "https://www.google.com/recaptcha/api/siteverify";
        private const double MinimumScore = 0.5; // Recommended threshold for reCAPTCHA v3

        public RecaptchaService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<RecaptchaService> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<RecaptchaVerificationResult> VerifyTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogWarning("reCAPTCHA token is null or empty");
                return new RecaptchaVerificationResult
                {
                    Success = false,
                    Score = 0.0,
                    ErrorCodes = new List<string> { "missing-input-response" }
                };
            }

            try
            {
                var secretKey = _configuration["Recaptcha:SecretKey"];
                if (string.IsNullOrWhiteSpace(secretKey))
                {
                    _logger.LogError("reCAPTCHA SecretKey is not configured in appsettings.json");
                    return new RecaptchaVerificationResult
                    {
                        Success = false,
                        Score = 0.0,
                        ErrorCodes = new List<string> { "configuration-error" }
                    };
                }

                var httpClient = _httpClientFactory.CreateClient();
                var requestContent = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("secret", secretKey),
                    new KeyValuePair<string, string>("response", token)
                });

                var response = await httpClient.PostAsync(GoogleRecaptchaVerifyUrl, requestContent);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("reCAPTCHA verification failed with status code: {StatusCode}", response.StatusCode);
                    return new RecaptchaVerificationResult
                    {
                        Success = false,
                        Score = 0.0,
                        ErrorCodes = new List<string> { "http-error" }
                    };
                }

                var googleResponse = JsonSerializer.Deserialize<GoogleRecaptchaResponse>(responseString);
                if (googleResponse == null)
                {
                    _logger.LogError("Failed to deserialize reCAPTCHA response");
                    return new RecaptchaVerificationResult
                    {
                        Success = false,
                        Score = 0.0,
                        ErrorCodes = new List<string> { "deserialization-error" }
                    };
                }

                var result = new RecaptchaVerificationResult
                {
                    Success = googleResponse.Success,
                    Score = googleResponse.Score,
                    Action = googleResponse.Action,
                    ChallengeTimestamp = googleResponse.ChallengeTimestamp,
                    Hostname = googleResponse.Hostname,
                    ErrorCodes = googleResponse.ErrorCodes ?? new List<string>()
                };

                if (result.Success)
                {
                    _logger.LogInformation(
                        "reCAPTCHA verification successful. Score: {Score}, Action: {Action}",
                        result.Score,
                        result.Action);
                }
                else
                {
                    _logger.LogWarning(
                        "reCAPTCHA verification failed. Error codes: {ErrorCodes}",
                        string.Join(", ", result.ErrorCodes));
                }

                return result;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request error during reCAPTCHA verification");
                return new RecaptchaVerificationResult
                {
                    Success = false,
                    Score = 0.0,
                    ErrorCodes = new List<string> { "network-error" }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during reCAPTCHA verification");
                return new RecaptchaVerificationResult
                {
                    Success = false,
                    Score = 0.0,
                    ErrorCodes = new List<string> { "unexpected-error" }
                };
            }
        }

        public bool IsScoreAcceptable(double score)
        {
            return score >= MinimumScore;
        }

        /// <summary>
        /// Internal class to deserialize Google's reCAPTCHA response
        /// </summary>
        private class GoogleRecaptchaResponse
        {
            [JsonPropertyName("success")]
            public bool Success { get; set; }

            [JsonPropertyName("score")]
            public double Score { get; set; }

            [JsonPropertyName("action")]
            public string Action { get; set; } = string.Empty;

            [JsonPropertyName("challenge_ts")]
            public DateTime ChallengeTimestamp { get; set; }

            [JsonPropertyName("hostname")]
            public string Hostname { get; set; } = string.Empty;

            [JsonPropertyName("error-codes")]
            public List<string>? ErrorCodes { get; set; }
        }
    }
}
