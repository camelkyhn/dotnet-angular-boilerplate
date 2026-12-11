using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.Helpers;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Boilerplate.WebAPI.Handlers
{
    public sealed partial class GlobalExceptionHandler : IExceptionHandler
    {
        public const string HideExceptionDetailsPath = "ExceptionHandling:HideExceptionDetails";
        public const int ClientClosedRequestStatusCode = 499;

        private readonly ILocalizationHelper _localizationHelper;
        private readonly IProblemDetailsService _problemDetailsService;
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly bool _hideExceptionDetails;

        public GlobalExceptionHandler(ILocalizationHelper localizationHelper, IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger, IWebHostEnvironment webHostEnvironment, IConfiguration configuration)
        {
            _localizationHelper = localizationHelper;
            _problemDetailsService = problemDetailsService;
            _logger = logger;
            _hideExceptionDetails = configuration.GetValue<bool?>(HideExceptionDetailsPath) ?? !webHostEnvironment.IsDevelopment();
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (httpContext.Response.HasStarted)
            {
                return false;
            }

            if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
            {
                httpContext.Response.StatusCode = ClientClosedRequestStatusCode;
                return true;
            }

            var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
            ProblemDetails problemDetails;
            if (exception is BusinessException businessException)
            {
                LogBusinessException(businessException.MessageKey, businessException.Message, httpContext.Request.Method, httpContext.Request.Path.Value, traceId);
                problemDetails = businessException is ModelValidationException modelValidationException
                    ? AppProblemDetails.CreateValidation(modelValidationException.FieldErrors, businessException.StatusCode, businessException.MessageKey, _localizationHelper)
                    : AppProblemDetails.Create(businessException.StatusCode, businessException.MessageKey, _localizationHelper);
            }
            else if (exception is BadHttpRequestException badHttpRequestException)
            {
                var messageKey = badHttpRequestException.StatusCode == StatusCodes.Status413PayloadTooLarge ? Errors.RequestTooLarge : Errors.InvalidRequest;
                LogBusinessException(messageKey, exception.Message, httpContext.Request.Method, httpContext.Request.Path.Value, traceId);
                problemDetails = AppProblemDetails.Create(badHttpRequestException.StatusCode, messageKey, _localizationHelper);
            }
            else
            {
                LogUnexpectedException(exception, httpContext.Request.Method, httpContext.Request.Path.Value, traceId);
                problemDetails = AppProblemDetails.Create(StatusCodes.Status500InternalServerError, Errors.Unexpected, _localizationHelper);
            }

            if (!_hideExceptionDetails)
            {
                problemDetails.Extensions[AppProblemDetails.ExceptionTypeExtension] = exception.GetType().Name;
                problemDetails.Extensions[AppProblemDetails.ExceptionMessageExtension] = exception.Message;
            }

            httpContext.Response.StatusCode = problemDetails.Status.GetValueOrDefault();
            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails,
                Exception = exception
            });
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "A business rule stopped the request. {MessageKey}: '{ExceptionMessage}', Method: '{Method}', Path: '{Path}', TraceId: '{TraceId}'")]
        private partial void LogBusinessException(string messageKey, string exceptionMessage, string method, string path, string traceId);

        [LoggerMessage(Level = LogLevel.Error, Message = "An unexpected exception occurred. Method: '{Method}', Path: '{Path}', TraceId: '{TraceId}'")]
        private partial void LogUnexpectedException(Exception exception, string method, string path, string traceId);
    }
}