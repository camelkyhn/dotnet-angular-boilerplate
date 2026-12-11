using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Boilerplate.Business.Services.Identity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Identity.Accounts;
using Boilerplate.Middleware.System.Options;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Boilerplate.WebAPI.Controllers.Identity
{
    [Area(Areas.Identity)]
    [Route("[area]/[controller]/[action]")]
    public class ExternalLoginController : AppController
    {
        private const string ProviderItem = "provider";

        private readonly ILoginService _loginService;
        private readonly ExternalLoginOptions _externalLoginOptions;
        private readonly ClientOptions _clientOptions;

        public ExternalLoginController(ILoginService loginService, IOptions<ExternalLoginOptions> externalLoginOptions, IOptions<ClientOptions> clientOptions)
        {
            _loginService = loginService;
            _externalLoginOptions = externalLoginOptions.Value;
            _clientOptions = clientOptions.Value;
        }

        [HttpGet]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        public List<string> GetProviderList()
        {
            return ExternalLoginAuthentications.GetEnabledProviderList(_externalLoginOptions);
        }

        [HttpGet]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [RateLimit(RateLimits.ExternalLogin)]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult Challenge([FromQuery] string provider, [FromQuery] bool rememberMe)
        {
            if (!ExternalLoginAuthentications.GetEnabledProviderList(_externalLoginOptions).Contains(provider))
            {
                return RedirectToClient(ExternalLogins.ErrorFragmentKey + "=" + Errors.ExternalLoginFailed);
            }

            var properties = new AuthenticationProperties { RedirectUri = Url.Action(nameof(Callback)) };
            properties.Items[ProviderItem] = provider;
            properties.Items[ExternalLogins.RememberMeItem] = rememberMe.ToString();
            return Challenge(properties, provider);
        }

        [HttpGet]
        [AllowAnonymous]
        [AllowDuringMaintenance]
        [ApiExplorerSettings(IgnoreApi = true)]
        public async Task<IActionResult> Callback()
        {
            var result = await HttpContext.AuthenticateAsync(ExternalLogins.Scheme);
            await HttpContext.SignOutAsync(ExternalLogins.Scheme);
            var dto = result.Succeeded ? CreateExternalLoginDto(result) : null;
            if (dto == null)
            {
                return RedirectToClient(ExternalLogins.ErrorFragmentKey + "=" + Errors.ExternalLoginFailed);
            }

            return RedirectToClient(ExternalLogins.TokenFragmentKey + "=" + Uri.EscapeDataString(_loginService.CreateExternalLoginToken(dto)));
        }

        private static ExternalLoginDto CreateExternalLoginDto(AuthenticateResult result)
        {
            var principal = result.Principal;
            var items = result.Properties.Items;
            var providerKey = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!items.TryGetValue(ProviderItem, out var provider) || string.IsNullOrEmpty(providerKey))
            {
                return null;
            }

            return new ExternalLoginDto
            {
                LoginProvider = provider,
                ProviderKey = providerKey,
                Email = principal.FindFirstValue(ClaimTypes.Email),
                IsEmailVerified = provider == ExternalLogins.Microsoft || bool.TryParse(principal.FindFirstValue(ExternalLogins.EmailVerifiedClaimType), out var isEmailVerified) && isEmailVerified,
                FirstName = principal.FindFirstValue(ClaimTypes.GivenName),
                LastName = principal.FindFirstValue(ClaimTypes.Surname),
                RememberMe = items.TryGetValue(ExternalLogins.RememberMeItem, out var rememberMe) && bool.TryParse(rememberMe, out var isRemembered) && isRemembered
            };
        }

        private RedirectResult RedirectToClient(string fragment)
        {
            return Redirect(ExternalLoginAuthentications.GetClientLoginUrl(_clientOptions) + "#" + fragment);
        }
    }
}