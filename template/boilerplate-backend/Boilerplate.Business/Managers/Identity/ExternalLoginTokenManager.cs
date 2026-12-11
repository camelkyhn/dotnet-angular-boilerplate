using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Microsoft.AspNetCore.DataProtection;
using StackExchange.Redis;

namespace Boilerplate.Business.Managers.Identity
{
    public interface IExternalLoginTokenManager
    {
        string Create(ExternalLoginDto dto);

        Task<ExternalLoginDto> RedeemAsync(string token);
    }

    [SingletonDependency]
    public class ExternalLoginTokenManager : IExternalLoginTokenManager
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

        private const string Purpose = "Boilerplate.ExternalLogin";

        private readonly ITimeLimitedDataProtector _protector;
        private readonly IConnectionMultiplexer _connectionMultiplexer;

        public ExternalLoginTokenManager(IDataProtectionProvider dataProtectionProvider, IConnectionMultiplexer connectionMultiplexer)
        {
            _protector = dataProtectionProvider.CreateProtector(Purpose).ToTimeLimitedDataProtector();
            _connectionMultiplexer = connectionMultiplexer;
        }

        public string Create(ExternalLoginDto dto)
        {
            return _protector.Protect(JsonSerializer.Serialize(dto), Lifetime);
        }

        public async Task<ExternalLoginDto> RedeemAsync(string token)
        {
            ExternalLoginDto dto;
            try
            {
                dto = JsonSerializer.Deserialize<ExternalLoginDto>(_protector.Unprotect(token));
            }
            catch (Exception exception) when (exception is CryptographicException or JsonException)
            {
                return null;
            }

            var key = Cache.ExternalLogins.RedeemedKeyPrefix + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            return await _connectionMultiplexer.GetDatabase().StringSetAsync(key, 1, Lifetime, When.NotExists) ? dto : null;
        }
    }
}