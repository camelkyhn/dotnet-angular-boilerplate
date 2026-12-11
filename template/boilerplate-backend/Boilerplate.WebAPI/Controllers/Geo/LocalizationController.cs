using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.Geo;
using Boilerplate.Middleware.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Controllers.Geo
{
    [Area(Areas.Geo)]
    [Route("[area]/[controller]/[action]")]
    public class LocalizationController : AppController
    {
        private readonly ILocalizationHelper _localizationHelper;

        public LocalizationController(ILocalizationHelper localizationHelper)
        {
            _localizationHelper = localizationHelper;
        }

        [HttpGet]
        public LocalizationDictionaryDto GetDictionary(string culture)
        {
            var resolvedCulture = _localizationHelper.IsSupportedCulture(culture) ? culture.ToLowerInvariant() : _localizationHelper.CurrentCulture;

            return new LocalizationDictionaryDto
            {
                Culture = resolvedCulture,
                DefaultCulture = Cultures.Default,
                SupportedCultures = Cultures.Supported.ToList(),
                Texts = new Dictionary<string, string>(_localizationHelper.GetTexts(resolvedCulture))
            };
        }
    }
}