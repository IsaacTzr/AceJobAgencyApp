using AceJobAgencyApp.Services;
using Microsoft.Extensions.Configuration;

namespace AceJobAgencyApp.Tests
{
    /// <summary>
    /// Simple test to verify encryption/decryption works correctly
    /// Run this to test the encryption service
    /// </summary>
    public class EncryptionTest
    {
        public static void TestEncryption()
        {
            // Simulate configuration
            var configValues = new Dictionary<string, string>
            {
                {"Encryption:Key", "qp8vJKx+M2Hf8YbN3Xw7Zk9Lm4Rn5Sq6Tt7Uu8Vv9Ww0="},
                {"Encryption:IV", "aB2cD3eF4gH5iJ6kL7mN8oP9="}
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(configValues!)
                .Build();

            var encryptionService = new EncryptionService(configuration);

            // Test NRIC encryption
            Console.WriteLine("=== Encryption Service Test ===\n");

            string originalNric = "S1234567A";
            Console.WriteLine($"Original NRIC: {originalNric}");

            string encrypted = encryptionService.EncryptNric(originalNric);
            Console.WriteLine($"Encrypted: {encrypted}");

            string decrypted = encryptionService.DecryptNric(encrypted);
            Console.WriteLine($"Decrypted: {decrypted}");

            bool isMatch = originalNric == decrypted;
            Console.WriteLine($"\n? Encryption Test: {(isMatch ? "PASSED" : "FAILED")}");

            // Test multiple NRICs
            string[] testNrics = { "S1234567A", "T9876543B", "F5555555C", "G1111111D" };
            Console.WriteLine("\n=== Testing Multiple NRICs ===");

            foreach (var nric in testNrics)
            {
                var enc = encryptionService.EncryptNric(nric);
                var dec = encryptionService.DecryptNric(enc);
                var match = nric == dec;
                Console.WriteLine($"{nric} ? {enc.Substring(0, 20)}... ? {dec} [{(match ? "?" : "?")}]");
            }

            Console.WriteLine("\nAll tests completed!");
        }
    }
}
