using AceJobAgencyApp.Data;
using AceJobAgencyApp.Models;
using AceJobAgencyApp.Services;
using Microsoft.EntityFrameworkCore;

namespace AceJobAgencyApp.Utilities
{
    /// <summary>
    /// Utility to fix plaintext NRIC data in the database
    /// Run this if you discover NRICs were stored without encryption
    /// </summary>
    public class FixPlaintextNRICs
    {
        public static async Task FixAsync(ApplicationDbContext context, IEncryptionService encryptionService)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("FIXING PLAINTEXT NRIC DATA");
            Console.WriteLine("===========================================\n");

            // Find users with potentially plaintext NRICs
            // Plaintext NRICs start with S or T and are short (9 characters)
            var users = await context.Users
                .Where(u => u.EncryptedNRIC != null)
                .ToListAsync();

            int fixedCount = 0;
            int alreadyEncrypted = 0;
            int errors = 0;

            foreach (var user in users)
            {
                if (string.IsNullOrEmpty(user.EncryptedNRIC))
                    continue;

                // Check if it looks like plaintext (starts with S or T, length < 20)
                if ((user.EncryptedNRIC.StartsWith("S") || user.EncryptedNRIC.StartsWith("T")) 
                    && user.EncryptedNRIC.Length < 20)
                {
                    try
                    {
                        Console.WriteLine($"Found plaintext NRIC for {user.Email}: {user.EncryptedNRIC}");
                        
                        // Re-encrypt it
                        string encryptedNric = encryptionService.EncryptNric(user.EncryptedNRIC);
                        user.EncryptedNRIC = encryptedNric;
                        
                        Console.WriteLine($"  ? Re-encrypted to: {encryptedNric.Substring(0, Math.Min(30, encryptedNric.Length))}...");
                        fixedCount++;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  ? Error encrypting NRIC for {user.Email}: {ex.Message}");
                        errors++;
                    }
                }
                else
                {
                    // Verify it's valid Base-64 encrypted data
                    try
                    {
                        var test = encryptionService.DecryptNric(user.EncryptedNRIC);
                        Console.WriteLine($"? {user.Email}: Already encrypted correctly");
                        alreadyEncrypted++;
                    }
                    catch
                    {
                        Console.WriteLine($"?? {user.Email}: NRIC appears encrypted but cannot decrypt. May need manual fix.");
                        errors++;
                    }
                }
            }

            // Save changes if any were fixed
            if (fixedCount > 0)
            {
                await context.SaveChangesAsync();
                Console.WriteLine($"\n? Successfully re-encrypted {fixedCount} NRIC(s)");
            }

            Console.WriteLine($"\n?? Summary:");
            Console.WriteLine($"  Fixed: {fixedCount}");
            Console.WriteLine($"  Already Encrypted: {alreadyEncrypted}");
            Console.WriteLine($"  Errors: {errors}");
            Console.WriteLine($"  Total Users: {users.Count}");
            Console.WriteLine("\n===========================================\n");
        }

        /// <summary>
        /// Check if there are any plaintext NRICs without fixing them
        /// </summary>
        public static async Task<int> CheckForPlaintextAsync(ApplicationDbContext context)
        {
            var plaintextCount = await context.Users
                .Where(u => u.EncryptedNRIC != null 
                    && u.EncryptedNRIC.Length < 20
                    && (u.EncryptedNRIC.StartsWith("S") || u.EncryptedNRIC.StartsWith("T")))
                .CountAsync();

            if (plaintextCount > 0)
            {
                Console.WriteLine($"?? WARNING: Found {plaintextCount} user(s) with plaintext NRIC in database!");
                Console.WriteLine($"   Run FixPlaintextNRICs.FixAsync() to fix this.");
            }
            else
            {
                Console.WriteLine($"? All NRICs appear to be encrypted correctly.");
            }

            return plaintextCount;
        }
    }
}
