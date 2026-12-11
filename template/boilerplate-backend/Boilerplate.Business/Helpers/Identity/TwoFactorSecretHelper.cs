using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.System.Options;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Helpers.Identity
{
    public interface ITwoFactorSecretHelper
    {
        string Protect(int userId, byte[] secret);

        byte[] Unprotect(int userId, string protectedSecret);
    }

    [SingletonDependency]
    public class TwoFactorSecretHelper : ITwoFactorSecretHelper
    {
        private const int MinimumKeyLength = 32;
        private const int EncryptionKeyLength = 32;

        public static readonly string InvalidKeyMessage = $"The '{AuthorizationOptions.Authorization}:{nameof(AuthorizationOptions.TwoFactor)}:{nameof(AuthorizationTwoFactorOptions.Key)}' setting must be at least {MinimumKeyLength} bytes long.";

        private static readonly byte[] KeyInfo = "Boilerplate.TwoFactorSecret"u8.ToArray();

        private readonly Lazy<byte[]> _encryptionKey;

        public TwoFactorSecretHelper(IOptions<AuthorizationOptions> authorizationOptions)
        {
            var key = authorizationOptions.Value.TwoFactor?.Key;
            _encryptionKey = new Lazy<byte[]>(() => DeriveEncryptionKey(key));
        }

        public string Protect(int userId, byte[] secret)
        {
            var payload = new byte[AesGcm.NonceByteSizes.MaxSize + secret.Length + AesGcm.TagByteSizes.MaxSize];
            var nonce = payload.AsSpan(0, AesGcm.NonceByteSizes.MaxSize);
            var cipherText = payload.AsSpan(nonce.Length, secret.Length);
            var tag = payload.AsSpan(nonce.Length + secret.Length);
            RandomNumberGenerator.Fill(nonce);
            using var aesGcm = new AesGcm(_encryptionKey.Value, AesGcm.TagByteSizes.MaxSize);
            aesGcm.Encrypt(nonce, secret, cipherText, tag, GetAssociatedData(userId));
            return Convert.ToBase64String(payload);
        }

        public byte[] Unprotect(int userId, string protectedSecret)
        {
            var payload = Convert.FromBase64String(protectedSecret);
            var secretLength = payload.Length - AesGcm.NonceByteSizes.MaxSize - AesGcm.TagByteSizes.MaxSize;
            if (secretLength <= 0)
            {
                throw new CryptographicException("The protected two-factor secret is too short.");
            }

            var secret = new byte[secretLength];
            using var aesGcm = new AesGcm(_encryptionKey.Value, AesGcm.TagByteSizes.MaxSize);
            aesGcm.Decrypt(payload.AsSpan(0, AesGcm.NonceByteSizes.MaxSize), payload.AsSpan(AesGcm.NonceByteSizes.MaxSize, secretLength), payload.AsSpan(AesGcm.NonceByteSizes.MaxSize + secretLength), secret, GetAssociatedData(userId));
            return secret;
        }

        private static byte[] GetAssociatedData(int userId)
        {
            var associatedData = new byte[sizeof(int)];
            BinaryPrimitives.WriteInt32BigEndian(associatedData, userId);
            return associatedData;
        }

        public static bool IsValidKey(string key)
        {
            return Encoding.UTF8.GetByteCount(key ?? string.Empty) >= MinimumKeyLength;
        }

        private static byte[] DeriveEncryptionKey(string key)
        {
            if (!IsValidKey(key))
            {
                throw new InvalidOperationException(InvalidKeyMessage);
            }

            return HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(key), EncryptionKeyLength, info: KeyInfo);
        }
    }
}