using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly IRecaptchaService _recaptchaService;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly ISessionManagementService _sessionManagementService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public LoginModel(
            SignInManager<ApplicationUser> signInManager, 
            ILogger<LoginModel> logger,
            IRecaptchaService recaptchaService,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            ISessionManagementService sessionManagementService,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _signInManager = signInManager;
            _logger = logger;
            _recaptchaService = recaptchaService;
            _auditService = auditService;
            _ipAddressService = ipAddressService;
            _sessionManagementService = sessionManagementService;
            _userManager = userManager;
            _environment = environment;
        }

        [BindProperty]
        public InputModel Input { get; set; } = default!;

        public IList<AuthenticationScheme> ExternalLogins { get; set; } = default!;

        public string? ReturnUrl { get; set; }
        
        public string RecaptchaSiteKey { get; set; } = string.Empty;
        
        public bool SessionExpired { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null, bool sessionExpired = false)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");
            
            SessionExpired = sessionExpired;

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            RecaptchaSiteKey = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Recaptcha:SiteKey"] ?? string.Empty;

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null, string? recaptchaToken = null)
        {
            returnUrl ??= Url.Content("~/");

            // Get IP address for audit logging
            var ipAddress = _ipAddressService.GetClientIpAddress();
            double? recaptchaScore = null;

            RecaptchaSiteKey = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Recaptcha:SiteKey"] ?? string.Empty;

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            // Verify reCAPTCHA token
            {
                if (string.IsNullOrWhiteSpace(recaptchaToken))
                {
                    ModelState.AddModelError(string.Empty, "reCAPTCHA verification failed. Please try again.");
                    _logger.LogWarning("Login attempt without reCAPTCHA token from {Email}", Input.Email);
                    
                    // Log failed login attempt
                    await _auditService.LogLoginAsync(null, false, Input.Email, "Missing reCAPTCHA token", null, ipAddress);
                    return Page();
                }

                var recaptchaResult = await _recaptchaService.VerifyTokenAsync(recaptchaToken);
                recaptchaScore = recaptchaResult.Score;
                
                if (!recaptchaResult.Success || !_recaptchaService.IsScoreAcceptable(recaptchaResult.Score))
                {
                    ModelState.AddModelError(string.Empty, 
                        "reCAPTCHA verification failed. You may be a bot. Please try again.");
                    _logger.LogWarning(
                        "Login failed reCAPTCHA verification for {Email}. Score: {Score}", 
                        Input.Email,
                        recaptchaResult.Score);
                    
                    // Log failed login with reCAPTCHA score
                    await _auditService.LogLoginAsync(null, false, Input.Email, "Failed reCAPTCHA", recaptchaScore, ipAddress);
                    return Page();
                }

                _logger.LogInformation("reCAPTCHA verification passed for login. Score: {Score}", recaptchaResult.Score);
            }

            if (ModelState.IsValid)
            {
                // Get user for audit logging
                var user = await _userManager.FindByEmailAsync(Input.Email);
                var userId = user?.Id;

                // This doesn't count login failures towards account lockout
                // To enable password failures to trigger account lockout, set lockoutOnFailure: true
                var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                
                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    
                    // Create session tracking
                    var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
                    var sessionId = await _sessionManagementService.CreateSessionAsync(userId!, ipAddress, userAgent);
                    
                    // Store session ID in HTTP session for middleware validation
                    HttpContext.Session.SetString("SessionId", sessionId);
                    
                    // Check for concurrent sessions
                    var hasConcurrentSessions = await _sessionManagementService.HasConcurrentSessionsAsync(userId!, sessionId);
                    if (hasConcurrentSessions)
                    {
                        _logger.LogWarning("User {UserId} has concurrent sessions active", userId);
                        // You can choose to either:
                        // 1. Terminate other sessions (uncomment below)
                        // await _sessionManagementService.TerminateOtherSessionsAsync(userId!, sessionId);
                        // 2. Or just log and allow (current behavior)
                    }
                    
                    // ? LOG SUCCESSFUL LOGIN
                    await _auditService.LogLoginAsync(userId, true, Input.Email, null, recaptchaScore, ipAddress);
                    
                    return LocalRedirect(returnUrl);
                }
                if (result.RequiresTwoFactor)
                {
                    // Log 2FA required
                    await _auditService.LogActivityAsync(userId, "Login-2FA-Required", true, "Two-factor authentication required", ipAddress);
                    return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
                }
                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    
                    // ? LOG LOCKOUT
                    await _auditService.LogLoginAsync(userId, false, Input.Email, "Account locked out", recaptchaScore, ipAddress);
                    
                    return RedirectToPage("./Lockout");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    
                    // ? LOG FAILED LOGIN
                    await _auditService.LogLoginAsync(userId, false, Input.Email, "Invalid credentials", recaptchaScore, ipAddress);
                    
                    return Page();
                }
            }

            // If we got this far, something failed, redisplay form
            await _auditService.LogFailedActionAsync(null, "Login", "Invalid model state", ipAddress);
            return Page();
        }
    }
}
