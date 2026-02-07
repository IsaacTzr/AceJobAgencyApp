namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Helper service to extract client IP address from HTTP context
    /// </summary>
    public interface IIpAddressService
    {
        /// <summary>
        /// Gets the client IP address from the current HTTP request
        /// </summary>
        string GetClientIpAddress();
    }

    public class IpAddressService : IIpAddressService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<IpAddressService> _logger;

        public IpAddressService(
            IHttpContextAccessor httpContextAccessor,
            ILogger<IpAddressService> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public string GetClientIpAddress()
        {
            try
            {
                var context = _httpContextAccessor.HttpContext;
                if (context == null)
                {
                    return "Unknown";
                }

                // Check for X-Forwarded-For header (if behind proxy/load balancer)
                var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
                if (!string.IsNullOrEmpty(forwardedFor))
                {
                    // X-Forwarded-For can contain multiple IPs, take the first one
                    var ips = forwardedFor.Split(',');
                    return ips[0].Trim();
                }

                // Check for X-Real-IP header (another common proxy header)
                var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
                if (!string.IsNullOrEmpty(realIp))
                {
                    return realIp.Trim();
                }

                // Fall back to RemoteIpAddress
                var remoteIp = context.Connection.RemoteIpAddress;
                if (remoteIp != null)
                {
                    // Convert IPv6 localhost to IPv4
                    if (remoteIp.ToString() == "::1")
                    {
                        return "127.0.0.1";
                    }
                    return remoteIp.ToString();
                }

                return "Unknown";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get client IP address");
                return "Unknown";
            }
        }
    }
}
