using Microsoft.AspNetCore.Mvc;

namespace AceJobAgencyApp.Controllers
{
    /// <summary>
    /// Controller for handling error pages
    /// </summary>
    public class ErrorController : Controller
    {
        private readonly ILogger<ErrorController> _logger;

        public ErrorController(ILogger<ErrorController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Handles status code errors (400, 403, 404, 429, 500)
        /// </summary>
        [Route("Error/{statusCode}")]
        public IActionResult HttpStatusCodeHandler(int statusCode)
        {
            _logger.LogWarning("HTTP Status Code {StatusCode} occurred. Path: {Path}",
                statusCode,
                HttpContext.Request.Path);

            return statusCode switch
            {
                400 => View("Error400"),
                403 => View("Error403"),
                404 => View("Error404"),
                429 => View("Error429"),
                500 => View("Error500"),
                _ => View("Error500") // Default to 500 for unknown errors
            };
        }
    }
}
