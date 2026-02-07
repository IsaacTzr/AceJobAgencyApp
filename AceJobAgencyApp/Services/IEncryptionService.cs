namespace AceJobAgencyApp.Services
{
    /// <summary>
    /// Interface for data encryption and decryption operations
    /// Uses AES-256 encryption for secure data storage
    /// </summary>
    public interface IEncryptionService
    {
        /// <summary>
        /// Encrypts a plain text string using AES-256
        /// </summary>
        /// <param name="plainText">The text to encrypt</param>
        /// <returns>Base64 encoded encrypted string</returns>
        string Encrypt(string plainText);

        /// <summary>
        /// Decrypts an encrypted string using AES-256
        /// </summary>
        /// <param name="encryptedText">Base64 encoded encrypted string</param>
        /// <returns>Decrypted plain text</returns>
        string Decrypt(string encryptedText);

        /// <summary>
        /// Encrypts sensitive user data (NRIC)
        /// </summary>
        /// <param name="nric">NRIC to encrypt</param>
        /// <returns>Encrypted NRIC</returns>
        string EncryptNric(string nric);

        /// <summary>
        /// Decrypts NRIC for display purposes
        /// </summary>
        /// <param name="encryptedNric">Encrypted NRIC</param>
        /// <returns>Decrypted NRIC</returns>
        string DecryptNric(string encryptedNric);

        /// <summary>
        /// Generates a secure random key for encryption
        /// </summary>
        /// <returns>Base64 encoded key</returns>
        string GenerateKey();

        /// <summary>
        /// Generates a secure random IV (Initialization Vector)
        /// </summary>
        /// <returns>Base64 encoded IV</returns>
        string GenerateIV();
    }
}
