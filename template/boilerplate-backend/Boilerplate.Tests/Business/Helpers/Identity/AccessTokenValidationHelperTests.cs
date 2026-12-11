using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Boilerplate.Business.Helpers.Identity;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Business.Helpers.Identity
{
    [TestClass]
    public sealed class AccessTokenValidationHelperTests
    {
        [TestMethod]
        [DataRow(null, false)]
        [DataRow("", false)]
        [DataRow("123456789012345678901234567890123456789012345678901234567890123", false)]
        [DataRow("1234567890123456789012345678901234567890123456789012345678901234", true)]
        public void AKeyMustBeAtLeast64BytesLong(string key, bool isValid)
        {
            Assert.AreEqual(isValid, AccessTokenValidationHelper.IsValidKey(key));
            StringAssert.Contains(AccessTokenValidationHelper.InvalidKeyMessage, "Authorization:Jwt:Key");
        }

        [TestMethod]
        [DataRow(null, false)]
        [DataRow("1234567890123456789012345678901", false)]
        [DataRow("12345678901234567890123456789012", true)]
        public void AnEmailTokenKeyMustBeAtLeast32BytesLong(string key, bool isValid)
        {
            Assert.AreEqual(isValid, AccountTokenHelper.IsValidKey(key));
            StringAssert.Contains(AccountTokenHelper.InvalidKeyMessage, "Authorization:EmailToken:Key");
        }

        [TestMethod]
        public void OnlyATokenSignedWithHmacSha512IsAccepted()
        {
            var options = ServiceMocks.CreateAuthorizationOptions().Jwt;
            var parameters = AccessTokenValidationHelper.CreateParameters(options);
            var handler = new JwtSecurityTokenHandler();

            handler.ValidateToken(CreateToken(options.Key, AccessTokenValidationHelper.SigningAlgorithm), parameters, out var validatedToken);

            Assert.AreEqual(SecurityAlgorithms.HmacSha512, ((JwtSecurityToken)validatedToken).Header.Alg);
            var hmacSha256Token = CreateToken(options.Key, SecurityAlgorithms.HmacSha256);
            Assert.Throws<SecurityTokenException>(() => handler.ValidateToken(hmacSha256Token, parameters, out _));
            var parametersWithoutAlgorithms = parameters.Clone();
            parametersWithoutAlgorithms.ValidAlgorithms = null;
            Assert.IsNotNull(handler.ValidateToken(hmacSha256Token, parametersWithoutAlgorithms, out _));
        }

        private static string CreateToken(string key, string algorithm)
        {
            var options = ServiceMocks.CreateAuthorizationOptions().Jwt;
            var handler = new JwtSecurityTokenHandler();
            return handler.WriteToken(handler.CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity([new Claim("Id", "2")]),
                Expires = DateTime.UtcNow.AddMinutes(5),
                Issuer = options.Issuer,
                Audience = options.Audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), algorithm)
            }));
        }
    }
}