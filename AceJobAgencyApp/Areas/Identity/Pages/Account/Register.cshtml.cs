using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using AceJobAgencyApp.ValidationAttributes;

namespace AceJobAgencyApp.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEncryptionService _encryptionService;
        private readonly IPasswordValidationService _passwordValidationService;
        private readonly IRecaptchaService _recaptchaService;
        private readonly IAuditService _auditService;
        private readonly IIpAddressService _ipAddressService;
        private readonly IPasswordManagementService _passwordManagementService;
        private readonly IWebHostEnvironment _environment;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            IEncryptionService encryptionService,
            IPasswordValidationService passwordValidationService,
            IRecaptchaService recaptchaService,
            IAuditService auditService,
            IIpAddressService ipAddressService,
            IPasswordManagementService passwordManagementService,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _encryptionService = encryptionService;
            _passwordValidationService = passwordValidationService;
            _recaptchaService = recaptchaService;
            _auditService = auditService;
            _ipAddressService = ipAddressService;
            _passwordManagementService = passwordManagementService;
            _environment = environment;
        }

        [BindProperty]
        public InputModel Input { get; set; } = default!;

        public string? ReturnUrl { get; set; }
        
        public string RecaptchaSiteKey { get; set; } = string.Empty;

        public IList<AuthenticationScheme> ExternalLogins { get; set; } = default!;

        public class InputModel
        {
            [Required(ErrorMessage = "First Name is required")]
            [StringLength(100, ErrorMessage = "First Name cannot exceed 100 characters")]
            [Display(Name = "First Name")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Last Name is required")]
            [StringLength(100, ErrorMessage = "Last Name cannot exceed 100 characters")]
            [Display(Name = "Last Name")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Gender is required")]
            [Display(Name = "Gender")]
            public string Gender { get; set; } = string.Empty;

            [Required(ErrorMessage = "NRIC is required")]
            [NricFormat]
            [Display(Name = "NRIC")]
            public string NRIC { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email is required")]
            [EmailAddress(ErrorMessage = "Invalid email format")]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            [StrongPassword]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Date of Birth is required")]
            [MinimumAge(18)]
            [Display(Name = "Date of Birth")]
            [DataType(DataType.Date)]
            public DateTime DateOfBirth { get; set; }

            [Required(ErrorMessage = "Resume is required")]
            [AllowedExtensions(".pdf", ".docx")]
            [MaxFileSize(5242880)] // 5MB
            [Display(Name = "Resume")]
            public IFormFile Resume { get; set; } = default!;

            [AllowedExtensions(".jpg", ".jpeg", ".png")]
            [MaxFileSize(2097152)] // 2MB
            [Display(Name = "Photo (Optional)")]
            public IFormFile? Photo { get; set; }

            [Required(ErrorMessage = "Please tell us about yourself")]
            [StringLength(1000, ErrorMessage = "About You cannot exceed 1000 characters")]
            [Display(Name = "Who Am I")]
            public string WhoAmI { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            RecaptchaSiteKey = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Recaptcha:SiteKey"] ?? string.Empty;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null, string? recaptchaToken = null)
        {
            returnUrl ??= Url.Content("~/");
            
            // Get IP address for audit logging
            var ipAddress = _ipAddressService.GetClientIpAddress();
            double? recaptchaScore = null;
            
            // Load site key for potential form redisplay
            RecaptchaSiteKey = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Recaptcha:SiteKey"] ?? string.Empty;
                
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            // Verify reCAPTCHA token
            {
                if (string.IsNullOrWhiteSpace(recaptchaToken))
                {
                    ModelState.AddModelError(string.Empty, "reCAPTCHA verification failed. Please try again.");
                    _logger.LogWarning("Registration attempt without reCAPTCHA token");
                    
                    // Log failed registration attempt
                    await _auditService.LogRegistrationAsync(null, false, Input.Email, null, ipAddress);
                    return Page();
                }

                var recaptchaResult = await _recaptchaService.VerifyTokenAsync(recaptchaToken);
                recaptchaScore = recaptchaResult.Score;
                
                if (!recaptchaResult.Success || !_recaptchaService.IsScoreAcceptable(recaptchaResult.Score))
                {
                    ModelState.AddModelError(string.Empty, 
                        "reCAPTCHA verification failed. You may be a bot. Please try again.");
                    _logger.LogWarning(
                        "Registration failed reCAPTCHA verification. Score: {Score}, Success: {Success}", 
                        recaptchaResult.Score, 
                        recaptchaResult.Success);
                    
                    // Log failed registration attempt with reCAPTCHA score
                    await _auditService.LogRegistrationAsync(null, false, Input.Email, recaptchaScore, ipAddress);
                    return Page();
                }

                _logger.LogInformation("reCAPTCHA verification passed. Score: {Score}", recaptchaResult.Score);
            }

            if (ModelState.IsValid)
            {
                // Additional server-side password validation
                var passwordValidation = await _passwordValidationService.ValidatePasswordStrengthAsync(Input.Password);
                if (!passwordValidation.IsValid)
                {
                    foreach (var error in passwordValidation.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                    
                    // Log failed registration attempt
                    await _auditService.LogFailedActionAsync(null, "Registration", "Password validation failed", ipAddress);
                    return Page();
                }

                // Check for duplicate email (extra validation)
                var existingUser = await _userManager.FindByEmailAsync(Input.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError(string.Empty, "An account with this email already exists.");
                    
                    // Log failed registration attempt
                    await _auditService.LogFailedActionAsync(null, "Registration", "Duplicate email", ipAddress);
                    return Page();
                }

                // Validate and save resume file
                string? resumePath = null;
                if (Input.Resume != null)
                {
                    var resumeResult = await SaveFileAsync(Input.Resume, "resumes");
                    if (!resumeResult.Success)
                    {
                        ModelState.AddModelError(string.Empty, resumeResult.ErrorMessage!);
                        
                        // Log failed registration attempt
                        await _auditService.LogFailedActionAsync(null, "Registration", "Resume upload failed", ipAddress);
                        return Page();
                    }
                    resumePath = resumeResult.FilePath;
                }

                // Validate and save photo file (optional)
                string? photoPath = null;
                if (Input.Photo != null)
                {
                    var photoResult = await SaveFileAsync(Input.Photo, "photos");
                    if (!photoResult.Success)
                    {
                        ModelState.AddModelError(string.Empty, photoResult.ErrorMessage!);
                        
                        // Log failed registration attempt
                        await _auditService.LogFailedActionAsync(null, "Registration", "Photo upload failed", ipAddress);
                        return Page();
                    }
                    photoPath = photoResult.FilePath;
                }

                // Create user with encrypted NRIC
                var user = CreateUser();

                await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

                // Set additional properties
                user.FirstName = SanitizeInput(Input.FirstName);
                user.LastName = SanitizeInput(Input.LastName);
                user.Gender = Input.Gender;
                user.DateOfBirth = Input.DateOfBirth;
                user.EncryptedNRIC = _encryptionService.EncryptNric(Input.NRIC); // Encrypt NRIC
                user.ResumePath = resumePath;
                user.PhotoPath = photoPath;
                user.WhoAmI = SanitizeInput(Input.WhoAmI); // Sanitize to prevent XSS

                // Create user with password (automatically hashed by Identity)
                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");

                    // ? SET INITIAL PASSWORD DATES
                    await _passwordManagementService.UpdatePasswordChangeDateAsync(user.Id);

                    // ? LOG SUCCESSFUL REGISTRATION
                    await _auditService.LogRegistrationAsync(user.Id, true, Input.Email, recaptchaScore, ipAddress);

                    // Save password to history for reuse prevention
                    try
                    {
                        await _passwordValidationService.SavePasswordHistoryAsync(user.Id, user.PasswordHash!);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error saving password history for user {UserId}", user.Id);
                    }

                    // Sign in the user
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return LocalRedirect(returnUrl);
                }

                // Log failed registration
                var errorMessages = string.Join(", ", result.Errors.Select(e => e.Description));
                await _auditService.LogRegistrationAsync(null, false, Input.Email, recaptchaScore, ipAddress);

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            else
            {
                // Log invalid model state
                await _auditService.LogFailedActionAsync(null, "Registration", "Invalid model state", ipAddress);
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }

        /// <summary>
        /// Saves uploaded file securely with validation
        /// </summary>
        private async Task<FileUploadResult> SaveFileAsync(IFormFile file, string subfolder)
        {
            try
            {
                // Validate file exists
                if (file == null || file.Length == 0)
                {
                    return new FileUploadResult { Success = false, ErrorMessage = "File is empty or not provided." };
                }

                // Create uploads directory if it doesn't exist
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", subfolder);
                Directory.CreateDirectory(uploadsFolder);

                // Generate unique filename to prevent overwriting and path traversal attacks
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // Additional security: Validate file content type
                var allowedContentTypes = new Dictionary<string, List<string>>
                {
                    { ".pdf", new List<string> { "application/pdf" } },
                    { ".docx", new List<string> { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" } },
                    { ".jpg", new List<string> { "image/jpeg" } },
                    { ".jpeg", new List<string> { "image/jpeg" } },
                    { ".png", new List<string> { "image/png" } }
                };

                if (allowedContentTypes.ContainsKey(fileExtension))
                {
                    if (!allowedContentTypes[fileExtension].Contains(file.ContentType.ToLowerInvariant()))
                    {
                        _logger.LogWarning("File upload rejected: content type mismatch. Expected {Expected}, got {Actual}",
                            string.Join(",", allowedContentTypes[fileExtension]), file.ContentType);
                    }
                }

                // Save file
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                // Return relative path for database storage
                var relativePath = $"/uploads/{subfolder}/{uniqueFileName}";
                _logger.LogInformation("File uploaded successfully: {FilePath}", relativePath);

                return new FileUploadResult
                {
                    Success = true,
                    FilePath = relativePath
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file");
                return new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = "An error occurred while uploading the file. Please try again."
                };
            }
        }

        /// <summary>
        /// Sanitizes user input to prevent XSS attacks
        /// </summary>
        private string SanitizeInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            // HTML encode to prevent XSS
            return HtmlEncoder.Default.Encode(input.Trim());
        }

        private class FileUploadResult
        {
            public bool Success { get; set; }
            public string? FilePath { get; set; }
            public string? ErrorMessage { get; set; }
        }
    }
}
