using System.Security.Cryptography;

namespace AceJobAgencyApp.Utilities
{
    /// <summary>
    /// Utility class to generate encryption keys for AES-256
    /// Run this to generate new keys for appsettings.json
    /// </summary>
    public static class GenerateEncryptionKeys
    {
        /// <summary>
        /// Generate and print encryption keys
        /// Call this method from Program.cs or a controller action
        /// </summary>
        public static void Generate()
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256; // AES-256
                aes.GenerateKey();
                aes.GenerateIV();

                var key = Convert.ToBase64String(aes.Key);
                var iv = Convert.ToBase64String(aes.IV);

                Console.WriteLine("========================================");
                Console.WriteLine("ENCRYPTION KEY CONFIGURATION");
                Console.WriteLine("========================================");
                Console.WriteLine("\nAdd this to your appsettings.json:\n");
                Console.WriteLine("\"Encryption\": {");
                Console.WriteLine($"  \"Key\": \"{key}\",");
                Console.WriteLine($"  \"IV\": \"{iv}\"");
                Console.WriteLine("}");
                Console.WriteLine("\n========================================");
                Console.WriteLine("IMPORTANT: Store these securely!");
                Console.WriteLine("For production, use Azure Key Vault or");
                Console.WriteLine("similar secure key management service.");
                Console.WriteLine("========================================\n");
            }
        }
    }
}
