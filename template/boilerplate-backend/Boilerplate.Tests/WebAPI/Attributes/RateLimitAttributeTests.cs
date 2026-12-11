using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Handlers;
using Boilerplate.Storage.Models;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using StackExchange.Redis;

namespace Boilerplate.Tests.WebAPI.Attributes
{
    [TestClass]
    public sealed class RateLimitAttributeTests
    {
        private const string IpAddress = "203.0.113.7";
        private static readonly TimeSpan IpWindow = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan EmailWindow = TimeSpan.FromHours(1);

        private IRateLimitCounterHandler _counterHandler;
        private MockLogger<RateLimitAttribute> _logger;
        private RateLimitingOptions _options;
        private RateLimitAttribute _attribute;
        private bool _isActionExecuted;

        [TestInitialize]
        public void Initialize()
        {
            _counterHandler = Substitute.For<IRateLimitCounterHandler>();
            _counterHandler.IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>()).Returns(new RateLimitCounter(1, IpWindow));
            _logger = new MockLogger<RateLimitAttribute>();
            _options = new RateLimitingOptions
            {
                Policies = new Dictionary<string, List<RateLimitRuleOptions>>
                {
                    [RateLimits.ForgotPassword] =
                    [
                        new RateLimitRuleOptions { Partition = RateLimitPartition.IpAddress, PermitLimit = 5, Window = IpWindow },
                        new RateLimitRuleOptions { Partition = RateLimitPartition.Email, PermitLimit = 3, Window = EmailWindow }
                    ]
                }
            };
            _attribute = new RateLimitAttribute(RateLimits.ForgotPassword);
        }

        [TestMethod]
        public async Task ARequestWithinTheLimitIsExecuted()
        {
            var context = CreateContext("bilbo@boilerplate.test");

            await _attribute.OnActionExecutionAsync(context, Next(context));

            Assert.IsTrue(_isActionExecuted);
            Assert.IsNull(context.Result);
            await _counterHandler.Received(1).IncrementAsync($"{RateLimits.KeyPrefix}:{RateLimits.ForgotPassword}:{RateLimitPartition.IpAddress}:{IpAddress}", IpWindow);
            await _counterHandler.Received(1).IncrementAsync(Arg.Is<string>(x => x.StartsWith($"{RateLimits.KeyPrefix}:{RateLimits.ForgotPassword}:{RateLimitPartition.Email}:", StringComparison.Ordinal)), EmailWindow);
        }

        [TestMethod]
        public async Task ARequestOverTheLimitIsRejectedWithTheLongestRetryAfter()
        {
            _counterHandler.IncrementAsync(Arg.Is<string>(x => x.Contains(RateLimitPartition.IpAddress.ToString(), StringComparison.Ordinal)), IpWindow).Returns(new RateLimitCounter(6, TimeSpan.FromSeconds(90.2)));
            _counterHandler.IncrementAsync(Arg.Is<string>(x => x.Contains(RateLimitPartition.Email.ToString(), StringComparison.Ordinal)), EmailWindow).Returns(new RateLimitCounter(4, TimeSpan.FromSeconds(1800)));
            var context = CreateContext("bilbo@boilerplate.test");

            await _attribute.OnActionExecutionAsync(context, Next(context));

            var result = (ProblemResult)context.Result;
            Assert.IsFalse(_isActionExecuted);
            Assert.AreEqual(StatusCodes.Status429TooManyRequests, result.StatusCode);
            Assert.AreEqual(Errors.TooManyRequests, result.MessageKey);
            Assert.AreEqual("1800", context.HttpContext.Response.Headers.RetryAfter.ToString());
        }

        [TestMethod]
        public async Task TheRetryAfterIsRoundedUpToAWholeSecond()
        {
            _counterHandler.IncrementAsync(Arg.Is<string>(x => x.Contains(RateLimitPartition.IpAddress.ToString(), StringComparison.Ordinal)), IpWindow).Returns(new RateLimitCounter(6, TimeSpan.FromMilliseconds(200)));
            var context = CreateContext(null);

            await _attribute.OnActionExecutionAsync(context, Next(context));

            Assert.AreEqual("1", context.HttpContext.Response.Headers.RetryAfter.ToString());
        }

        [TestMethod]
        public async Task TheEmailIsCountedCaseAndSpaceInsensitivelyWithoutStoringItInTheKey()
        {
            var firstContext = CreateContext("Bilbo@BOILERPLATE.test");
            var secondContext = CreateContext("  bilbo@boilerplate.test ");

            await _attribute.OnActionExecutionAsync(firstContext, Next(firstContext));
            await _attribute.OnActionExecutionAsync(secondContext, Next(secondContext));

            var emailKeys = _counterHandler.ReceivedCalls()
                .Select(x => (string)x.GetArguments()[0])
                .Where(x => x.Contains(RateLimitPartition.Email.ToString(), StringComparison.Ordinal))
                .ToList();
            Assert.HasCount(2, emailKeys);
            Assert.AreEqual(emailKeys[0], emailKeys[1]);
            Assert.DoesNotContain("bilbo", emailKeys[0], StringComparison.OrdinalIgnoreCase);
        }

        [TestMethod]
        public async Task ARequestWithoutAnEmailIsCountedOnlyByItsIpAddress()
        {
            var context = CreateContext(null);

            await _attribute.OnActionExecutionAsync(context, Next(context));

            Assert.IsTrue(_isActionExecuted);
            await _counterHandler.Received(1).IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>());
        }

        [TestMethod]
        public async Task TheUserPartitionCountsTheSignedInUserAndSkipsAnAnonymousRequest()
        {
            _options.Policies[RateLimits.ChangePassword] = [new RateLimitRuleOptions { Partition = RateLimitPartition.User, PermitLimit = 5, Window = IpWindow }];
            var attribute = new RateLimitAttribute(RateLimits.ChangePassword);
            var signedInContext = CreateContext(null);
            signedInContext.HttpContext.User = MockHttpContexts.CreatePrincipal(MockUsers.MemberId);
            var anonymousContext = CreateContext(null);

            await attribute.OnActionExecutionAsync(signedInContext, Next(signedInContext));
            await attribute.OnActionExecutionAsync(anonymousContext, Next(anonymousContext));

            await _counterHandler.Received(1).IncrementAsync($"{RateLimits.KeyPrefix}:{RateLimits.ChangePassword}:{RateLimitPartition.User}:{MockUsers.MemberId}", IpWindow);
            await _counterHandler.Received(1).IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>());
        }

        [TestMethod]
        public async Task APolicyWithoutAConfigurationIsNotLimited()
        {
            var attribute = new RateLimitAttribute(RateLimits.Login);
            var context = CreateContext("bilbo@boilerplate.test");

            await attribute.OnActionExecutionAsync(context, Next(context));

            Assert.IsTrue(_isActionExecuted);
            await _counterHandler.DidNotReceiveWithAnyArgs().IncrementAsync(null, TimeSpan.Zero);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task AnUnavailableCounterAllowsTheRequestAndIsLogged(bool isTimeout)
        {
            Exception exception = isTimeout ? new RedisTimeoutException("Timeout.", CommandStatus.Unknown) : new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Down.");
            _counterHandler.IncrementAsync(Arg.Any<string>(), Arg.Any<TimeSpan>()).ThrowsAsync(exception);
            var context = CreateContext("bilbo@boilerplate.test");

            await _attribute.OnActionExecutionAsync(context, Next(context));

            Assert.IsTrue(_isActionExecuted);
            Assert.IsNull(context.Result);
            Assert.AreEqual(LogLevel.Warning, _logger.Entries.Single().Level);
            Assert.AreSame(exception, _logger.Entries.Single().Exception);
        }

        private ActionExecutingContext CreateContext(string email)
        {
            var services = new ServiceCollection()
                .AddSingleton(Options.Create(_options))
                .AddSingleton(_counterHandler)
                .AddSingleton<ILogger<RateLimitAttribute>>(_logger)
                .BuildServiceProvider();
            var httpContext = new DefaultHttpContext { RequestServices = services };
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(IpAddress);
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var arguments = new Dictionary<string, object> { ["dto"] = new ForgotPasswordDto { Email = email } };
            return new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), arguments, new object());
        }

        private ActionExecutionDelegate Next(ActionExecutingContext context)
        {
            return () =>
            {
                _isActionExecuted = true;
                return Task.FromResult(new ActionExecutedContext(context, new List<IFilterMetadata>(), new object()));
            };
        }
    }
}