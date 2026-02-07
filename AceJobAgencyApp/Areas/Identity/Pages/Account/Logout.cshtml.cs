using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account
{
    public class LogoutModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LogoutModel> _logger;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly ISessionManagementService _sessionManagementService;
        private readonly UserManager<ApplicationUser> _userManager;

        public LogoutModel(
            SignInManager<ApplicationUser> signInManager, 
            ILogger<LogoutModel> logger,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            ISessionManagementService sessionManagementService,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _logger = logger;
            _auditService = auditService;
            _ipAddressService = ipAddressService;
            _sessionManagementService = sessionManagementService;
            _userManager = userManager;
        }

        public async Task<IActionResult> OnPost(string? returnUrl = null)
        {
            // Get IP address for audit logging
            var ipAddress = _ipAddressService.GetClientIpAddress();
            
            // Get user before signing out
            var user = await _userManager.GetUserAsync(User);
            var userId = user?.Id;
            
            // Get session ID and terminate it
            var sessionId = HttpContext.Session.GetString("SessionId");
            if (!string.IsNullOrEmpty(sessionId))
            {
                await _sessionManagementService.TerminateSessionAsync(sessionId);
            }
            
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            
            // ? LOG LOGOUT
            if (!string.IsNullOrEmpty(userId))
            {
                await _auditService.LogLogoutAsync(userId, ipAddress);
            }
            
            // Clear session
            HttpContext.Session.Clear();
            
            if (returnUrl != null)
            {
                return LocalRedirect(returnUrl);
            }
            else
            {
                return Redirect("/");
            }
        }
    }
}
