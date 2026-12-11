using System;
using System.Security.Cryptography.X509Certificates;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.System.Options;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace Boilerplate.WebAPI.Extensions
{
    public static class DataProtections
    {
        public static void AddSharedDataProtection(this IServiceCollection services, string certificate, IHostEnvironment environment)
        {
            if (!string.IsNullOrWhiteSpace(certificate))
            {
                services.AddSharedDataProtection(X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(certificate), null));
                return;
            }

            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException($"The '{DataProtectionKeyOptions.DataProtection}:{nameof(DataProtectionKeyOptions.Certificate)}' setting is required outside the Development environment.");
            }
        }

        public static IDataProtectionBuilder AddSharedDataProtection(this IServiceCollection services, X509Certificate2 certificate)
        {
            services.AddOptions<KeyManagementOptions>().Configure<IConnectionMultiplexer>((options, connectionMultiplexer) => options.XmlRepository = new RedisXmlRepository(() => connectionMultiplexer.GetDatabase(), DataProtectionKeys.RedisKey));
            return services.AddDataProtection()
                .SetApplicationName(DataProtectionKeys.ApplicationName)
                .ProtectKeysWithCertificate(certificate)
                .UnprotectKeysWithAnyCertificate(certificate);
        }
    }
}