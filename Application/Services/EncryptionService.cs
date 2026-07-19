using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services
{
    public class EncryptionService
    {
        private readonly byte[] _key;

        public EncryptionService(IConfiguration config)
        {
            var keyStr = config["Encryption:Key"] ?? throw new InvalidOperationException("Encryption:Key is missing in appsettings.json");
            _key = Encoding.UTF8.GetBytes(keyStr.PadRight(32)[..32]);
        }

        public byte[] EncryptBytes(byte[] plainBytes)
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = _key;
            aes.Mode = CipherMode.CBC;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            var encrypted = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

            var result = new byte[aes.IV.Length + encrypted.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
            Buffer.BlockCopy(encrypted, 0, result, aes.IV.Length, encrypted.Length);
            return result;
        }

        public async Task EncryptStreamAsync(Stream sourceStream, Stream destStream)
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = _key;
            aes.Mode = CipherMode.CBC;
            aes.GenerateIV();

            await destStream.WriteAsync(aes.IV, 0, aes.IV.Length);

            using var encryptor = aes.CreateEncryptor();
            await using var crypto = new CryptoStream(destStream, encryptor, CryptoStreamMode.Write, leaveOpen: true);
            await sourceStream.CopyToAsync(crypto);
            await crypto.FlushFinalBlockAsync();
        }

        public byte[] DecryptBytes(byte[] encryptedBytesWithIv)
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Key = _key;
            aes.Mode = CipherMode.CBC;

            var iv = new byte[16];
            var encrypted = new byte[encryptedBytesWithIv.Length - 16];

            Buffer.BlockCopy(encryptedBytesWithIv, 0, iv, 0, 16);
            Buffer.BlockCopy(encryptedBytesWithIv, 16, encrypted, 0, encrypted.Length);

            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
        }
    }
}
