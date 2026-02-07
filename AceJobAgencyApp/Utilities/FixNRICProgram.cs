using AceJobAgencyApp.Data;
using AceJobAgencyApp.Services;
using AceJobAgencyApp.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AceJobAgencyApp.Utilities
{
    /// <summary>
    /// Utility class to fix plaintext NRIC data in the database
    /// Call FixNRICProgram.RunAsync() from a controller action or startup
    /// </summary>
    public static class FixNRICProgram
    {
        public static async Task RunAsync(IServiceProvider serviceProvider)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("ACE JOB AGENCY - NRIC ENCRYPTION FIX");
            Console.WriteLine("===========================================\n");

            using (var scope = serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var encryptionService = scope.ServiceProvider.GetRequiredService<IEncryptionService>();

                Console.WriteLine("Step 1: Checking for plaintext NRICs...\n");
                int plaintextCount = await FixPlaintextNRICs.CheckForPlaintextAsync(context);

                if (plaintextCount > 0)
                {
                    Console.WriteLine("\nStep 2: Fixing plaintext NRICs...\n");
                    await FixPlaintextNRICs.FixAsync(context, encryptionService);
                    Console.WriteLine("\n? Fix completed!");
                }
            }
        }
    }
}
