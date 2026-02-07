using System.Diagnostics;
using System.Security.Cryptography;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AceJobAgencyApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEncryptionService _encryptionService;
        private readonly ISessionManagementService _sessionManagementService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            IEncryptionService encryptionService,
            ISessionManagementService sessionManagementService,
            ILogger<HomeController> logger)
        {
            _userManager = userManager;
            _encryptionService = encryptionService;
            _sessionManagementService = sessionManagementService;
            _logger = logger;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return RedirectToPage("/Identity/Account/Login");
                }

                // Decrypt NRIC for display
                string? decryptedNric = null;
                if (!string.IsNullOrEmpty(user.EncryptedNRIC))
                {
                    try
                    {
                        decryptedNric = _encryptionService.DecryptNric(user.EncryptedNRIC);
                    }
                    catch (CryptographicException ex) when (ex.Message.Contains("not valid Base-64"))
                    {
                        _logger.LogError(ex, "NRIC appears to be stored in plaintext for user {UserId}. Database shows: {Value}", 
                            user.Id, 
                            user.EncryptedNRIC?.Substring(0, Math.Min(20, user.EncryptedNRIC?.Length ?? 0)));
                        decryptedNric = "[DATA ENCRYPTION ERROR - Please contact support]";
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error decrypting NRIC for user {UserId}", user.Id);
                        decryptedNric = "[Decryption Error]";
                    }
                }

                // Get current session information
                var sessionId = HttpContext.Session.GetString("SessionId");
                var currentSession = !string.IsNullOrEmpty(sessionId)
                    ? await _sessionManagementService.GetSessionInfoAsync(sessionId)
                    : null;

                // Get all active sessions
                var activeSessions = await _sessionManagementService.GetActiveSessionsAsync(user.Id);

                // Mark current session
                if (currentSession != null)
                {
                    var currentSessionInList = activeSessions.FirstOrDefault(s => s.SessionId == sessionId);
                    if (currentSessionInList != null)
                    {
                        currentSessionInList.IsCurrent = true;
                    }
                }

                var viewModel = new HomeViewModel
                {
                    User = user,
                    DecryptedNRIC = decryptedNric,
                    CurrentSession = currentSession,
                    ActiveSessions = activeSessions
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading homepage");
                return RedirectToAction("Error", new { statusCode = 500 });
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode = null)
        {
            if (statusCode.HasValue)
            {
                return RedirectToAction("HttpStatusCodeHandler", "Error", new { statusCode = statusCode.Value });
            }

            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminateSession(string sessionId)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return RedirectToPage("/Identity/Account/Login");
                }

                // Get current session to prevent self-termination
                var currentSessionId = HttpContext.Session.GetString("SessionId");
                if (sessionId == currentSessionId)
                {
                    TempData["Error"] = "You cannot terminate your current session. Please use Logout instead.";
                    return RedirectToAction("Index");
                }

                await _sessionManagementService.TerminateSessionAsync(sessionId);
                TempData["Success"] = "Session terminated successfully.";
                
                _logger.LogInformation("User {UserId} terminated session {SessionId}", user.Id, sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error terminating session {SessionId}", sessionId);
                TempData["Error"] = "Failed to terminate session.";
            }

            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminateAllOtherSessions()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return RedirectToPage("/Identity/Account/Login");
                }

                var currentSessionId = HttpContext.Session.GetString("SessionId");
                if (string.IsNullOrEmpty(currentSessionId))
                {
                    TempData["Error"] = "No active session found.";
                    return RedirectToAction("Index");
                }

                await _sessionManagementService.TerminateOtherSessionsAsync(user.Id, currentSessionId);
                TempData["Success"] = "All other sessions have been terminated.";
                
                _logger.LogInformation("User {UserId} terminated all other sessions", user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error terminating other sessions");
                TempData["Error"] = "Failed to terminate other sessions.";
            }

            return RedirectToAction("Index");
        }
    }
}
