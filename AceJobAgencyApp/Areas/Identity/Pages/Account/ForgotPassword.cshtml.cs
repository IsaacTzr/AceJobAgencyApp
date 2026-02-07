using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _auditService = auditService;
            _ipAddressService = ipAddressService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = default!;

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (ModelState.IsValid)
            {
                var ipAddress = _ipAddressService.GetClientIpAddress();
                var user = await _userManager.FindByEmailAsync(Input.Email);
                
                if (user == null)
                {
                    // Don't reveal that the user does not exist
                    // Still log the attempt for security monitoring
                    await _auditService.LogActivityAsync(null, "PasswordResetRequest", false, 
                        $"Email: {Input.Email} - User not found", ipAddress);
                    
                    return RedirectToPage("./ForgotPasswordConfirmation");
                }

                // Generate password reset token
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                
                var callbackUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "Identity", code },
                    protocol: Request.Scheme);

                // Send reset email
                await _emailSender.SendEmailAsync(
                    Input.Email,
                    "Reset Password - Ace Job Agency",
                    $@"<html>
                    <body style='font-family: Arial, sans-serif;'>
                        <h2>Password Reset Request</h2>
                        <p>Hello {user.FirstName},</p>
                        <p>You have requested to reset your password for your Ace Job Agency account.</p>
                        <p>Please click the link below to reset your password:</p>
                        <p><a href='{HtmlEncoder.Default.Encode(callbackUrl!)}' 
                              style='background-color: #007bff; color: white; padding: 10px 20px; 
                                     text-decoration: none; border-radius: 5px;'>
                            Reset Password
                        </a></p>
                        <p>If you did not request this password reset, please ignore this email.</p>
                        <p>This link will expire in 24 hours.</p>
                        <hr>
                        <p style='color: #666; font-size: 12px;'>
                            This is an automated message from Ace Job Agency. Please do not reply to this email.
                        </p>
                    </body>
                    </html>");

                // Log successful password reset request
                await _auditService.LogActivityAsync(user.Id, "PasswordResetRequest", true, 
                    $"Reset email sent to: {Input.Email}", ipAddress);
                
                _logger.LogInformation("Password reset email sent to {Email}", Input.Email);

                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            return Page();
        }
    }
}
