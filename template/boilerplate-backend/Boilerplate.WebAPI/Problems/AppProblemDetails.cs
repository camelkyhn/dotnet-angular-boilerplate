using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Boilerplate.Middleware.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Boilerplate.WebAPI.Problems
{
    public static class AppProblemDetails
    {
        public const string CodeExtension = "code";
        public const string TraceIdExtension = "traceId";
        public const string ExceptionTypeExtension = "exceptionType";
        public const string ExceptionMessageExtension = "exceptionMessage";

        public static ProblemDetails Create(int statusCode, string messageKey, ILocalizationHelper localizationHelper)
        {
            return Fill(new ProblemDetails(), statusCode, messageKey, localizationHelper);
        }

        public static HttpValidationProblemDetails CreateValidation(IReadOnlyDictionary<string, string[]> fieldErrors, int statusCode, string messageKey, ILocalizationHelper localizationHelper)
        {
            var errors = fieldErrors.ToDictionary(x => x.Key, x => x.Value.Select(messageKeyOrText => localizationHelper.Localize(messageKeyOrText)).Distinct().ToArray());
            return Fill(new HttpValidationProblemDetails(errors), statusCode, messageKey, localizationHelper);
        }

        public static void AddTraceId(ProblemDetailsContext context)
        {
            context.ProblemDetails.Extensions[TraceIdExtension] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        }

        private static TProblemDetails Fill<TProblemDetails>(TProblemDetails problemDetails, int statusCode, string messageKey, ILocalizationHelper localizationHelper) where TProblemDetails : ProblemDetails
        {
            problemDetails.Status = statusCode;
            problemDetails.Detail = localizationHelper.Localize(messageKey);
            problemDetails.Extensions[CodeExtension] = messageKey;
            return problemDetails;
        }
    }
}