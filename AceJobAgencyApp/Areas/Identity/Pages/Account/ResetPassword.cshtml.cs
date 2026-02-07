using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using AceJobAgencyApp.ValidationAttributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPasswordValidationService _passwordValidationService;
        private readonly IPasswordManagementService _passwordManagementService;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly ILogger<ResetPasswordModel> _logger;

        public ResetPasswordModel(
            UserManager<ApplicationUser> userManager,
            IPasswordValidationService passwordValidationService,
            IPasswordManagementService passwordManagementService,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            ILogger<ResetPasswordModel> logger)
        {
            _userManager = userManager;
            _passwordValidationService = passwordValidationService;
            _passwordManagementService = passwordManagementService;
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

            [Required]
            [StrongPassword]
            [DataType(DataType.Password)]
            [Display(Name = "New Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required]
            public string Code { get; set; } = string.Empty;
        }

        public IActionResult OnGet(string? code = null)
        {
            if (code == null)
            {
                return BadRequest("A code must be supplied for password reset.");
            }
            else
            {
                Input = new InputModel
                {
                    Code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code))
                };
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var ipAddress = _ipAddressService.GetClientIpAddress();
            var user = await _userManager.FindByEmailAsync(Input.Email);
            
            if (user == null)
            {
                // Don't reveal that the user does not exist
                await _auditService.LogActivityAsync(null, "PasswordReset", false, 
                    $"Email: {Input.Email} - User not found", ipAddress);
                return RedirectToPage("./ResetPasswordConfirmation");
            }

            // Check password history (prevent reuse)
            if (await _passwordManagementService.IsPasswordInHistoryAsync(user.Id, Input.Password))
            {
                ModelState.AddModelError(string.Empty, 
                    "You cannot reuse your last 2 passwords. Please choose a different password.");
                await _auditService.LogActivityAsync(user.Id, "PasswordReset", false, 
                    "Password in history", ipAddress);
                return Page();
            }

            // Additional server-side password validation
            var passwordValidation = await _passwordValidationService.ValidatePasswordStrengthAsync(Input.Password);
            if (!passwordValidation.IsValid)
            {
                foreach (var error in passwordValidation.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
                await _auditService.LogActivityAsync(user.Id, "PasswordReset", false, 
                    "Password validation failed", ipAddress);
                return Page();
            }

            var result = await _userManager.ResetPasswordAsync(user, Input.Code, Input.Password);
            
            if (result.Succeeded)
            {
                // Update password change date
                await _passwordManagementService.UpdatePasswordChangeDateAsync(user.Id);
                
                // Save to password history
                try
                {
                    var updatedUser = await _userManager.FindByIdAsync(user.Id);
                    if (updatedUser?.PasswordHash != null)
                    {
                        await _passwordValidationService.SavePasswordHistoryAsync(user.Id, updatedUser.PasswordHash);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error saving password history for user {UserId}", user.Id);
                }

                // Log successful password reset
                await _auditService.LogActivityAsync(user.Id, "PasswordReset", true, 
                    "Password reset successful via email link", ipAddress);
                
                _logger.LogInformation("Password reset successful for user {Email}", Input.Email);

                return RedirectToPage("./ResetPasswordConfirmation");
            }

            // Log failed password reset
            var errorMessages = string.Join(", ", result.Errors.Select(e => e.Description));
            await _auditService.LogActivityAsync(user.Id, "PasswordReset", false, 
                $"Reset failed: {errorMessages}", ipAddress);

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            
            return Page();
        }
    }
}
