using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Load rate limiting configuration
builder.Configuration.AddJsonFile("appsettings.RateLimit.json", optional: true, reloadOnChange: true);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Configure Identity with ApplicationUser and strict password requirements
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // Sign-in settings
    options.SignIn.RequireConfirmedAccount = false; // Changed to false for easier testing

    // Password settings - Min 12 chars with complexity
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 12;
    options.Password.RequiredUniqueChars = 1;

    // Lockout settings -  3 failed attempts
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.AllowedForNewUsers = true;

    // User settings - Unique email
    options.User.RequireUniqueEmail = true;

    // Token settings for password reset
    options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultProvider;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Register custom services
builder.Services.AddScoped<IPasswordValidationService, PasswordValidationService>();
builder.Services.AddSingleton<IEncryptionService, EncryptionService>();
builder.Services.AddScoped<IRecaptchaService, RecaptchaService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IIpAddressService, IpAddressService>();
builder.Services.AddScoped<ISessionManagementService, SessionManagementService>();
builder.Services.AddScoped<IErrorLoggingService, ErrorLoggingService>();
builder.Services.AddScoped<IPasswordManagementService, PasswordManagementService>();
builder.Services.AddTransient<IEmailSender, EmailSender>();

// Register HttpClient for reCAPTCHA service
builder.Services.AddHttpClient();

// Register HttpContextAccessor for IP address service
builder.Services.AddHttpContextAccessor();

// Register background service for session cleanup
builder.Services.AddHostedService<AceJobAgencyApp.BackgroundServices.SessionCleanupService>();

// Configure rate limiting
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Configure session for session management
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20); // 20 minute timeout
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Configure application cookies for security
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = true;
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage(); // Show detailed errors in development
    app.UseMigrationsEndPoint();
}
else
{
    // Use custom error handler instead of default
    app.UseExceptionHandler("/Error/500");
    
    // Add global exception handler middleware (only in production)
    app.UseMiddleware<AceJobAgencyApp.Middleware.GlobalExceptionHandlerMiddleware>();
    
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Add security headers middleware (should be early in pipeline)
app.UseMiddleware<AceJobAgencyApp.Middleware.SecurityHeadersMiddleware>();

// Add status code pages with re-execute
app.UseStatusCodePagesWithReExecute("/Error/{0}");

app.UseHttpsRedirection();

// Enable static files (CSS, JS, images)
app.UseStaticFiles();

app.UseRouting();

// Add rate limiting middleware (after routing, before authentication)
app.UseIpRateLimiting();

// Add session middleware before authentication
app.UseSession();

app.UseAuthentication();

// Add session validation middleware after authentication
app.UseMiddleware<AceJobAgencyApp.Middleware.SessionValidationMiddleware>();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
