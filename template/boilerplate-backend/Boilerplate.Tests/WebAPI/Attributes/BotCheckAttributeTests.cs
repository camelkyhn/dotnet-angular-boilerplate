using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Altcha;
using Altcha.AspNetCore;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.WebAPI.Attributes
{
    [TestClass]
    public sealed class BotCheckAttributeTests : IDisposable
    {
        private ServiceProvider _services;
        private MockLogger<BotCheckAttribute> _logger;
        private int _actionCount;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new MockLogger<BotCheckAttribute>();
            _services = new ServiceCollection()
                .AddAltcha(options =>
                {
                    options.HmacSignatureSecret = "boilerplate-tests-altcha-signature-secret-0001";
                    options.HmacKeySignatureSecret = "boilerplate-tests-altcha-key-signature-secret-01";
                    options.Challenge.Cost = 1;
                    options.Challenge.CounterMin = 1;
                    options.Challenge.CounterMax = 4;
                })
                .AddSingleton<ILogger<BotCheckAttribute>>(_logger)
                .BuildServiceProvider();
        }

        public void Dispose()
        {
            _services?.Dispose();
        }

        [TestMethod]
        public async Task ASolvedChallengeLetsTheRequestThroughOnlyOnce()
        {
            var payload = CreateSolvedPayload();

            await new BotCheckAttribute().OnActionExecutionAsync(CreateContext(payload), Next);
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => new BotCheckAttribute().OnActionExecutionAsync(CreateContext(payload), Next));

            Assert.AreEqual(1, _actionCount);
            Assert.AreEqual(Errors.BotCheckFailed, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, exception.StatusCode);
            StringAssert.Contains(_logger.Entries.Single().Message, nameof(AltchaErrorCode.Replayed));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("not-a-payload")]
        public async Task AMissingOrMalformedPayloadIsRejected(string payload)
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => new BotCheckAttribute().OnActionExecutionAsync(CreateContext(payload), Next));

            Assert.AreEqual(Errors.BotCheckFailed, exception.MessageKey);
            Assert.AreEqual(0, _actionCount);
        }

        [TestMethod]
        public async Task AChallengeSignedWithAnotherSecretIsRejected()
        {
            var challenge = AltchaPow.CreateChallenge(new CreateChallengeOptions
            {
                Algorithm = "PBKDF2/SHA-256",
                Cost = 1,
                Counter = 2,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
                HmacSignatureSecret = "another-secret-which-the-api-does-not-know"
            });
            var payload = Encode(challenge, AltchaPow.SolveChallenge(new SolveChallengeOptions { Challenge = challenge }, default));

            await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => new BotCheckAttribute().OnActionExecutionAsync(CreateContext(payload), Next));

            Assert.AreEqual(0, _actionCount);
        }

        private string CreateSolvedPayload()
        {
            var challenge = _services.GetRequiredService<IAltchaService>().CreateChallenge(new DefaultHttpContext());
            return Encode(challenge, AltchaPow.SolveChallenge(new SolveChallengeOptions { Challenge = challenge }, default));
        }

        private static string Encode(Challenge challenge, Solution solution)
        {
            var json = JsonSerializer.Serialize(new Payload { Challenge = challenge, Solution = solution }, AltchaJson.SerializerOptions);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private ActionExecutingContext CreateContext(string payload)
        {
            var httpContext = new DefaultHttpContext { RequestServices = _services };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var arguments = new Dictionary<string, object> { ["dto"] = new ForgotPasswordDto { Email = "mira@boilerplate.test", Altcha = payload } };
            return new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), arguments, new object());
        }

        private Task<ActionExecutedContext> Next()
        {
            _actionCount++;
            return Task.FromResult<ActionExecutedContext>(null);
        }
    }
}