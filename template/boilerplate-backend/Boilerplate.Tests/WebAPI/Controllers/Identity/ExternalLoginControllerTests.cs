using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Controllers.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Controllers.Identity
{
    [TestClass]
    public sealed class ExternalLoginControllerTests
    {
        private const string ClientLoginUrl = ServiceMocks.ClientBaseUrl + "/Home/Login";

        private ControllerMocks _mocks;
        private IAuthenticationService _authenticationService;
        private ExternalLoginController _controller;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ControllerMocks();
            _authenticationService = Substitute.For<IAuthenticationService>();
            var externalLoginOptions = new ExternalLoginOptions { Google = new ExternalLoginProviderOptions { IsEnabled = true, ClientId = "google-id", ClientSecret = "google-secret" } };
            _controller = new ExternalLoginController(_mocks.LoginService, Options.Create(externalLoginOptions), Options.Create(new ClientOptions { BaseUrl = ServiceMocks.ClientBaseUrl + "/" }))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(_authenticationService).BuildServiceProvider() } },
                Url = Substitute.For<IUrlHelper>()
            };
            _controller.Url.Action(Arg.Any<UrlActionContext>()).Returns("/Identity/ExternalLogin/Callback");
        }

        [TestMethod]
        public void EveryActionIsAnonymousAndAllowedDuringTheMaintenance()
        {
            CollectionAssert.AreEquivalent(new List<string> { "GetProviderList", "Challenge", "Callback" }, MockControllerActions.GetActionNames<ExternalLoginController>());
            foreach (var action in MockControllerActions.GetActionNames<ExternalLoginController>())
            {
                Assert.AreEqual("GET", MockControllerActions.GetHttpMethod<ExternalLoginController>(action));
                Assert.IsTrue(MockControllerActions.IsAnonymous<ExternalLoginController>(action));
            }
        }

        [TestMethod]
        public void GetProviderListReturnsOnlyTheEnabledProviders()
        {
            CollectionAssert.AreEqual(new List<string> { ExternalLogins.Google }, _controller.GetProviderList());
        }

        [TestMethod]
        public void ChallengeSendsTheUserToAnEnabledProviderWithTheRememberChoice()
        {
            var result = _controller.Challenge(ExternalLogins.Google, true) as ChallengeResult;

            Assert.IsNotNull(result);
            CollectionAssert.AreEqual(new List<string> { ExternalLogins.Google }, result.AuthenticationSchemes.ToList());
            Assert.AreEqual("/Identity/ExternalLogin/Callback", result.Properties.RedirectUri);
            Assert.AreEqual(bool.TrueString, result.Properties.Items[ExternalLogins.RememberMeItem]);
        }

        [TestMethod]
        [DataRow(ExternalLogins.Microsoft)]
        [DataRow("Unknown")]
        [DataRow(null)]
        public void ChallengeSendsTheUserBackForAProviderThatIsNotEnabled(string provider)
        {
            var result = _controller.Challenge(provider, false) as RedirectResult;

            Assert.AreEqual(ClientLoginUrl + "#externalLoginError=" + Errors.ExternalLoginFailed, result?.Url);
        }

        [TestMethod]
        public async Task CallbackSendsTheUserBackWithATokenOfTheProviderIdentity()
        {
            var properties = new AuthenticationProperties();
            properties.Items["provider"] = ExternalLogins.Google;
            properties.Items[ExternalLogins.RememberMeItem] = bool.TrueString;
            var principal = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, "subject"),
                new Claim(ClaimTypes.Email, "mira@boilerplate.test"),
                new Claim(ExternalLogins.EmailVerifiedClaimType, "True"),
                new Claim(ClaimTypes.GivenName, "Mira"),
                new Claim(ClaimTypes.Surname, "Member")
            ], ExternalLogins.Scheme));
            _authenticationService.AuthenticateAsync(Arg.Any<HttpContext>(), ExternalLogins.Scheme).Returns(AuthenticateResult.Success(new AuthenticationTicket(principal, properties, ExternalLogins.Scheme)));
            _mocks.LoginService.CreateExternalLoginToken(Arg.Any<ExternalLoginDto>()).Returns("protected+token");

            var result = await _controller.Callback() as RedirectResult;

            Assert.AreEqual(ClientLoginUrl + "#externalLoginToken=protected%2Btoken", result?.Url);
            _mocks.LoginService.Received(1).CreateExternalLoginToken(Arg.Is<ExternalLoginDto>(x =>
                x.LoginProvider == ExternalLogins.Google && x.ProviderKey == "subject" && x.Email == "mira@boilerplate.test" && x.IsEmailVerified && x.FirstName == "Mira" && x.LastName == "Member" && x.RememberMe));
            await _authenticationService.Received(1).SignOutAsync(Arg.Any<HttpContext>(), ExternalLogins.Scheme, Arg.Any<AuthenticationProperties>());
        }

        [TestMethod]
        public async Task CallbackTreatsAMissingVerificationOfGoogleAsUnverified()
        {
            var properties = new AuthenticationProperties();
            properties.Items["provider"] = ExternalLogins.Google;
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "subject"), new Claim(ClaimTypes.Email, "mira@boilerplate.test")], ExternalLogins.Scheme));
            _authenticationService.AuthenticateAsync(Arg.Any<HttpContext>(), ExternalLogins.Scheme).Returns(AuthenticateResult.Success(new AuthenticationTicket(principal, properties, ExternalLogins.Scheme)));

            await _controller.Callback();

            _mocks.LoginService.Received(1).CreateExternalLoginToken(Arg.Is<ExternalLoginDto>(x => !x.IsEmailVerified && !x.RememberMe));
        }

        [TestMethod]
        public async Task CallbackSendsTheUserBackWithAnErrorWhenTheProviderLoginFailed()
        {
            _authenticationService.AuthenticateAsync(Arg.Any<HttpContext>(), ExternalLogins.Scheme).Returns(AuthenticateResult.NoResult());

            var result = await _controller.Callback() as RedirectResult;

            Assert.AreEqual(ClientLoginUrl + "#externalLoginError=" + Errors.ExternalLoginFailed, result?.Url);
            _mocks.LoginService.DidNotReceiveWithAnyArgs().CreateExternalLoginToken(default);
        }
    }
}