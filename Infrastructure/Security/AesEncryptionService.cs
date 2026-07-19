using Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Security
{
    public class AesEncryptionService: IEncryptionService
    {
        // Replace with secure connection strings/key vault retrieval configurations in production environments
        private static readonly byte[] SystemKey = Encoding.UTF8.GetBytes("7X!rWz2m%P9bK#vF5sQ8wYvE1cNxD3eG"); // 32 bytes (AES-256)
        private static readonly byte[] SystemIv = Encoding.UTF8.GetBytes("nB6vM9xZ2qW4rT7y");  // 16 bytes IV

        public byte[] EncryptBytes(byte[] clearBytes)
        {
            using var aes = Aes.Create();
            aes.Key = SystemKey;
            aes.IV = SystemIv;

            using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var outputMemoryStream = new MemoryStream();
            using (var cryptoStream = new CryptoStream(outputMemoryStream, encryptor, CryptoStreamMode.Write))
            {
                cryptoStream.Write(clearBytes, 0, clearBytes.Length);
                cryptoStream.FlushFinalBlock();
            }
            return outputMemoryStream.ToArray();
        }

        public byte[] DecryptBytes(byte[] cipherBytes)
        {
            using var aes = Aes.Create();
            aes.Key = SystemKey;
            aes.IV = SystemIv;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var outputMemoryStream = new MemoryStream();
            using (var cryptoStream = new CryptoStream(outputMemoryStream, decryptor, CryptoStreamMode.Write))
            {
                cryptoStream.Write(cipherBytes, 0, cipherBytes.Length);
                cryptoStream.FlushFinalBlock();
            }
            return outputMemoryStream.ToArray();
        }
    }
}
