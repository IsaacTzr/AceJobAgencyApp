using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IPasswordValidationService _passwordValidationService;
        private readonly IPasswordManagementService _passwordManagementService;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly ILogger<ChangePasswordModel> _logger;

        public ChangePasswordModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IPasswordValidationService passwordValidationService,
            IPasswordManagementService passwordManagementService,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            ILogger<ChangePasswordModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _passwordValidationService = passwordValidationService;
            _passwordManagementService = passwordManagementService;
            _auditService = auditService;
            _ipAddressService = ipAddressService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = default!;

        [TempData]
        public string? StatusMessage { get; set; }

        public int? DaysUntilExpiry { get; set; }
        public int? DaysSinceLastChange { get; set; }
        public bool MustChangePassword { get; set; }

        public class InputModel
        {
            [Required]
            [DataType(DataType.Password)]
            [Display(Name = "Current password")]
            public string OldPassword { get; set; } = string.Empty;

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 12)]
            [DataType(DataType.Password)]
            [Display(Name = "New password")]
            public string NewPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm new password")]
            [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            // Check if user must change password
            MustChangePassword = await _passwordManagementService.MustChangePasswordAsync(user.Id);

            // Get password age information
            DaysUntilExpiry = await _passwordManagementService.GetDaysUntilExpiryAsync(user.Id);
            DaysSinceLastChange = await _passwordManagementService.GetDaysSinceLastChangeAsync(user.Id);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            var ipAddress = _ipAddressService.GetClientIpAddress();

            // Check if user can change password (minimum age policy)
            var (canChange, reason) = await _passwordManagementService.CanChangePasswordAsync(user.Id);
            if (!canChange)
            {
                ModelState.AddModelError(string.Empty, reason ?? "You cannot change your password at this time.");
                await _auditService.LogActivityAsync(user.Id, "PasswordChange-MinAgeViolation", false, reason, ipAddress);
                return Page();
            }

            // Verify old password
            var changePasswordResult = await _userManager.ChangePasswordAsync(user, Input.OldPassword, Input.NewPassword);
            if (!changePasswordResult.Succeeded)
            {
                foreach (var error in changePasswordResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                await _auditService.LogActivityAsync(user.Id, "PasswordChange-Failed", false, "Invalid current password", ipAddress);
                return Page();
            }

            // Validate new password meets requirements
            var validationResult = await _passwordValidationService.ValidatePasswordStrengthAsync(Input.NewPassword);
            if (!validationResult.IsValid)
            {
                foreach (var error in validationResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
                // Revert password change
                await _userManager.ChangePasswordAsync(user, Input.NewPassword, Input.OldPassword);
                await _auditService.LogActivityAsync(user.Id, "PasswordChange-ValidationFailed", false, string.Join(", ", validationResult.Errors), ipAddress);
                return Page();
            }

            // Check password history
            var isInHistory = await _passwordManagementService.IsPasswordInHistoryAsync(user.Id, Input.NewPassword);
            if (isInHistory)
            {
                ModelState.AddModelError(string.Empty, "You cannot reuse your last 2 passwords. Please choose a different password.");
                // Revert password change
                await _userManager.ChangePasswordAsync(user, Input.NewPassword, Input.OldPassword);
                await _auditService.LogActivityAsync(user.Id, "PasswordChange-HistoryViolation", false, "Password reuse detected", ipAddress);
                return Page();
            }

            // Update password change date and expiry
            await _passwordManagementService.UpdatePasswordChangeDateAsync(user.Id);

            // Sign in user again to refresh security stamp
            await _signInManager.RefreshSignInAsync(user);

            _logger.LogInformation("User changed their password successfully.");
            await _auditService.LogActivityAsync(user.Id, "PasswordChange-Success", true, "Password changed successfully", ipAddress);

            StatusMessage = "Your password has been changed successfully.";
            return RedirectToPage();
        }
    }
}
