using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace DotnetAngularBoilerplate.Generation
{
    public static class DevelopmentSecretWriter
    {
        public static void Write(string settingsFilePath, string certificateSubject)
        {
            var bytes = File.ReadAllBytes(settingsFilePath);
            var hasByteOrderMark = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
            var content = new UTF8Encoding(false).GetString(bytes);
            var secretDictionary = new Dictionary<string[], string>
            {
                [["Authorization", "Jwt", "Key"]] = CreateHexSecret(64),
                [["Authorization", "EmailToken", "Key"]] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
                [["Authorization", "TwoFactor", "Key"]] = CreateHexSecret(32),
                [["Altcha", "HmacSignatureSecret"]] = CreateHexSecret(32),
                [["Altcha", "HmacKeySignatureSecret"]] = CreateHexSecret(32),
                [["DataProtection", "Certificate"]] = CreateCertificate(certificateSubject)
            };

            using (var document = JsonDocument.Parse(content.TrimStart('﻿')))
            {
                foreach (var (path, secret) in secretDictionary)
                {
                    var element = document.RootElement;
                    foreach (var name in path)
                    {
                        element = element.GetProperty(name);
                    }

                    var oldValue = element.GetString();
                    if (string.IsNullOrEmpty(oldValue) || !content.Contains($"\"{oldValue}\"", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"The '{string.Join(':', path)}' setting of '{settingsFilePath}' could not be replaced.");
                    }

                    content = content.Replace($"\"{oldValue}\"", $"\"{secret}\"", StringComparison.Ordinal);
                }
            }

            File.WriteAllText(settingsFilePath, content.TrimStart('\uFEFF'), new UTF8Encoding(hasByteOrderMark));
        }

        private static string CreateHexSecret(int byteCount)
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(byteCount));
        }

        private static string CreateCertificate(string subject)
        {
            using var key = RSA.Create(3072);
            var request = new CertificateRequest($"CN={subject}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddYears(5));
            return Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12));
        }
    }
}