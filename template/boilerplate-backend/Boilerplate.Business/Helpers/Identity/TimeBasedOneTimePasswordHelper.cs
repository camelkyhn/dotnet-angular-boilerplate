using System;
using System.Buffers.Binary;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Boilerplate.Business.Helpers.Identity
{
    public static class TimeBasedOneTimePasswordHelper
    {
        public const int SecretLength = 20;
        public const int CodeLength = 6;
        public const int PeriodSeconds = 30;
        public const int AllowedTimeStepDrift = 1;
        public const string Algorithm = "SHA256";

        private const int CodeModulus = 1_000_000;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        public static byte[] GenerateSecret()
        {
            return RandomNumberGenerator.GetBytes(SecretLength);
        }

        public static long GetTimeStep(DateTimeOffset time)
        {
            return time.ToUnixTimeSeconds() / PeriodSeconds;
        }

        public static string ComputeCode(byte[] secret, long timeStep)
        {
            Span<byte> counter = stackalloc byte[sizeof(long)];
            BinaryPrimitives.WriteInt64BigEndian(counter, timeStep);
            Span<byte> hash = stackalloc byte[HMACSHA256.HashSizeInBytes];
            HMACSHA256.HashData(secret, counter, hash);
            var offset = hash[^1] & 0x0F;
            var binaryCode = BinaryPrimitives.ReadInt32BigEndian(hash.Slice(offset, sizeof(int))) & int.MaxValue;
            return (binaryCode % CodeModulus).ToString("D" + CodeLength.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        public static bool IsCodeFormat(string code)
        {
            return code is { Length: CodeLength } && code.All(char.IsAsciiDigit);
        }

        public static long? FindTimeStep(byte[] secret, string code, DateTimeOffset time)
        {
            if (!IsCodeFormat(code))
            {
                return null;
            }

            var codeBytes = Encoding.ASCII.GetBytes(code);
            var currentTimeStep = GetTimeStep(time);
            long? matchedTimeStep = null;
            for (var drift = -AllowedTimeStepDrift; drift <= AllowedTimeStepDrift; drift++)
            {
                var timeStep = currentTimeStep + drift;
                if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(ComputeCode(secret, timeStep)), codeBytes))
                {
                    matchedTimeStep ??= timeStep;
                }
            }

            return matchedTimeStep;
        }

        public static string ToBase32(byte[] bytes)
        {
            var builder = new StringBuilder((bytes.Length * 8 + 4) / 5);
            var buffer = 0;
            var bitCount = 0;
            foreach (var value in bytes)
            {
                buffer = ((buffer << 8) | value) & 0xFFFF;
                bitCount += 8;
                while (bitCount >= 5)
                {
                    builder.Append(Base32Alphabet[(buffer >> (bitCount - 5)) & 0x1F]);
                    bitCount -= 5;
                }
            }

            if (bitCount > 0)
            {
                builder.Append(Base32Alphabet[(buffer << (5 - bitCount)) & 0x1F]);
            }

            return builder.ToString();
        }
    }
}