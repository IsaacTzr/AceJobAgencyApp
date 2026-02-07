using Microsoft.AspNetCore.Identity.UI.Services;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Email sender service for sending confirmation emails
    /// For production, implement with SendGrid, AWS SES, or SMTP
    /// </summary>
    public class EmailSender : IEmailSender
    {
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(ILogger<EmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // For development, just log the email
            _logger.LogInformation("===============================================");
            _logger.LogInformation("EMAIL NOTIFICATION");
            _logger.LogInformation("===============================================");
            _logger.LogInformation($"To: {email}");
            _logger.LogInformation($"Subject: {subject}");
            _logger.LogInformation($"Body: {htmlMessage}");
            _logger.LogInformation("===============================================");

            // TODO: Implement actual email sending for production
            // Examples:
            // - SendGrid: https://sendgrid.com/
            // - AWS SES: https://aws.amazon.com/ses/
            // - SMTP: Use SmtpClient

            return Task.CompletedTask;
        }
    }
}
