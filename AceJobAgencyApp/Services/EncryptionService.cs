using System.Security.Cryptography;
using System.Text;

namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Encryption service using AES-256 encryption
    /// Implements secure encryption/decryption for sensitive data
    /// </summary>
    public class EncryptionService : IEncryptionService
    {
        private readonly IConfiguration _configuration;
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public EncryptionService(IConfiguration configuration)
        {
            _configuration = configuration;

            // Load encryption key and IV from configuration
            var keyString = _configuration["Encryption:Key"];
            var ivString = _configuration["Encryption:IV"];

            if (string.IsNullOrEmpty(keyString) || string.IsNullOrEmpty(ivString))
            {
                throw new InvalidOperationException(
                    "Encryption key and IV must be configured in appsettings.json. " +
                    "Use IEncryptionService.GenerateKey() and GenerateIV() to create secure values.");
            }

            _key = Convert.FromBase64String(keyString);
            _iv = Convert.FromBase64String(ivString);

            // Validate key and IV lengths
            if (_key.Length != 32) // AES-256 requires 32 bytes (256 bits)
            {
                throw new InvalidOperationException("Encryption key must be 32 bytes (256 bits) for AES-256.");
            }

            if (_iv.Length != 16) // AES requires 16 bytes (128 bits) IV
            {
                throw new InvalidOperationException("Encryption IV must be 16 bytes (128 bits).");
            }
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrWhiteSpace(plainText))
            {
                throw new ArgumentException("Cannot encrypt null or empty string", nameof(plainText));
            }

            try
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Key = _key;
                    aes.IV = _iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                    using (MemoryStream msEncrypt = new MemoryStream())
                    {
                        using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        {
                            using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                            {
                                swEncrypt.Write(plainText);
                            }
                            return Convert.ToBase64String(msEncrypt.ToArray());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("Error encrypting data.", ex);
            }
        }

        public string Decrypt(string encryptedText)
        {
            if (string.IsNullOrWhiteSpace(encryptedText))
            {
                throw new ArgumentException("Cannot decrypt null or empty string", nameof(encryptedText));
            }

            try
            {
                byte[] cipherText = Convert.FromBase64String(encryptedText);

                using (Aes aes = Aes.Create())
                {
                    aes.Key = _key;
                    aes.IV = _iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                    using (MemoryStream msDecrypt = new MemoryStream(cipherText))
                    {
                        using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                        {
                            using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                            {
                                return srDecrypt.ReadToEnd();
                            }
                        }
                    }
                }
            }
            catch (FormatException ex)
            {
                throw new CryptographicException(
                    $"Error decrypting data: The encrypted text is not valid Base-64. " +
                    $"Data may have been stored in plaintext. Value: '{encryptedText?.Substring(0, Math.Min(20, encryptedText?.Length ?? 0))}...'",

                    ex);
            }
            catch (Exception ex)
            {
                throw new CryptographicException("Error decrypting data. The data may be corrupted or the key may be incorrect.", ex);
            }
        }

        public string EncryptNric(string nric)
        {
            if (string.IsNullOrEmpty(nric))
            {
                return string.Empty;
            }

            // Remove any whitespace and convert to uppercase for consistency
            nric = nric.Trim().ToUpper().Replace(" ", "");

            return Encrypt(nric);
        }

        public string DecryptNric(string encryptedNric)
        {
            if (string.IsNullOrEmpty(encryptedNric))
            {
                return string.Empty;
            }

            return Decrypt(encryptedNric);
        }

        public string GenerateKey()
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256; // AES-256
                aes.GenerateKey();
                return Convert.ToBase64String(aes.Key);
            }
        }

        public string GenerateIV()
        {
            using (Aes aes = Aes.Create())
            {
                aes.GenerateIV();
                return Convert.ToBase64String(aes.IV);
            }
        }
    }

    /// <summary>
    /// Helper class to generate encryption keys
    /// Use this in development to generate secure keys for appsettings.json
    /// </summary>
    public static class EncryptionKeyGenerator
    {
        /// <summary>
        /// Generates a new AES-256 key and IV pair
        /// </summary>
        /// <returns>Tuple containing Key and IV as Base64 strings</returns>
        public static (string Key, string IV) GenerateKeyPair()
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.GenerateKey();
                aes.GenerateIV();

                return (
                    Key: Convert.ToBase64String(aes.Key),
                    IV: Convert.ToBase64String(aes.IV)
                );
            }
        }

        /// <summary>
        /// Prints encryption key configuration to console
        /// Use this to generate keys for appsettings.json
        /// </summary>
        public static void PrintKeyConfiguration()
        {
            var (key, iv) = GenerateKeyPair();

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
