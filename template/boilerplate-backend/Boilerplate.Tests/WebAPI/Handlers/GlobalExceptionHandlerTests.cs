using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Handlers;
using Boilerplate.WebAPI.Problems;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Handlers
{
    [TestClass]
    public sealed class GlobalExceptionHandlerTests
    {
        private const string TraceIdentifier = "trace-identifier";
        private const string ProblemContentType = "application/problem+json";

        private MockLogger<GlobalExceptionHandler> _logger;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new MockLogger<GlobalExceptionHandler>();
        }

        [TestMethod]
        [DataRow(StatusCodes.Status413PayloadTooLarge, Errors.RequestTooLarge)]
        [DataRow(StatusCodes.Status400BadRequest, Errors.InvalidRequest)]
        public async Task AnUnreadableRequestReturnsItsStatusCodeInsteadOfAnUnexpectedError(int statusCode, string messageKey)
        {
            var httpContext = CreateHttpContext();

            var isHandled = await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new BadHttpRequestException("Request body too large.", statusCode), CancellationToken.None);

            var problem = ReadProblem(httpContext);
            Assert.IsTrue(isHandled);
            Assert.AreEqual(statusCode, httpContext.Response.StatusCode);
            Assert.AreEqual(MockLocalization.Translate(messageKey), problem.Detail);
            Assert.AreEqual(messageKey, ReadExtension(problem, AppProblemDetails.CodeExtension));
            Assert.AreEqual(LogLevel.Information, _logger.Entries.Single().Level);
        }

        [TestMethod]
        public async Task ABusinessExceptionReturnsItsStatusCodeAndTheLocalizedMessageAsAProblem()
        {
            var httpContext = CreateHttpContext();

            var isHandled = await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new NotFoundException("Role"), CancellationToken.None);

            var problem = ReadProblem(httpContext);
            var entry = _logger.Entries.Single();
            Assert.IsTrue(isHandled);
            Assert.AreEqual(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
            Assert.AreEqual(ProblemContentType, httpContext.Response.ContentType);
            Assert.AreEqual(StatusCodes.Status404NotFound, problem.Status);
            Assert.AreEqual(MockLocalization.Translate(Errors.NotFound), problem.Detail);
            Assert.AreEqual(Errors.NotFound, ReadExtension(problem, AppProblemDetails.CodeExtension));
            Assert.AreEqual(TraceIdentifier, ReadExtension(problem, AppProblemDetails.TraceIdExtension));
            Assert.IsEmpty(problem.Errors);
            Assert.AreEqual(LogLevel.Information, entry.Level);
            Assert.IsNull(entry.Exception);
            StringAssert.Contains(entry.Message, $"{Errors.NotFound}: 'Role'");
        }

        [TestMethod]
        public async Task ABusinessRuleExceptionReturnsAnUnprocessableContentByDefault()
        {
            var httpContext = CreateHttpContext();

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new BusinessRuleException(Errors.WrongLoginAttempt), CancellationToken.None);

            var problem = ReadProblem(httpContext);
            Assert.AreEqual(StatusCodes.Status422UnprocessableEntity, httpContext.Response.StatusCode);
            Assert.AreEqual(MockLocalization.Translate(Errors.WrongLoginAttempt), problem.Detail);
            Assert.AreEqual(Errors.WrongLoginAttempt, ReadExtension(problem, AppProblemDetails.CodeExtension));
        }

        [TestMethod]
        public async Task ABusinessRuleExceptionReturnsItsOwnStatusCode()
        {
            var httpContext = CreateHttpContext();

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new BusinessRuleException(Errors.EmailTaken, StatusCodes.Status409Conflict), CancellationToken.None);

            Assert.AreEqual(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
            Assert.AreEqual(Errors.EmailTaken, ReadExtension(ReadProblem(httpContext), AppProblemDetails.CodeExtension));
        }

        [TestMethod]
        public async Task AModelValidationExceptionReturnsTheLocalizedFieldErrors()
        {
            var httpContext = CreateHttpContext();
            var exception = new ModelValidationException(new Dictionary<string, string[]>
            {
                ["ImageFileRecordId"] = [Errors.InvalidImage],
                ["Email"] = [Errors.EmailTaken, Errors.RequiredField]
            });

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, exception, CancellationToken.None);

            var problem = ReadProblem(httpContext);
            Assert.AreEqual(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
            Assert.AreEqual(MockLocalization.Translate(Errors.Validation), problem.Detail);
            Assert.AreEqual(Errors.Validation, ReadExtension(problem, AppProblemDetails.CodeExtension));
            CollectionAssert.AreEqual(new[] { MockLocalization.Translate(Errors.InvalidImage) }, problem.Errors["ImageFileRecordId"]);
            CollectionAssert.AreEqual(new[] { MockLocalization.Translate(Errors.EmailTaken), MockLocalization.Translate(Errors.RequiredField) }, problem.Errors["Email"]);
        }

        [TestMethod]
        public async Task AnUnexpectedExceptionReturnsAServerErrorAndIsLoggedAsAnError()
        {
            var httpContext = CreateHttpContext();
            var exception = new InvalidOperationException("Connection string: secret");

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, exception, CancellationToken.None);

            var problem = ReadProblem(httpContext);
            var entry = _logger.Entries.Single();
            Assert.AreEqual(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
            Assert.AreEqual(MockLocalization.Translate(Errors.Unexpected), problem.Detail);
            Assert.AreEqual(Errors.Unexpected, ReadExtension(problem, AppProblemDetails.CodeExtension));
            Assert.AreEqual(TraceIdentifier, ReadExtension(problem, AppProblemDetails.TraceIdExtension));
            Assert.AreEqual(LogLevel.Error, entry.Level);
            Assert.AreSame(exception, entry.Exception);
            StringAssert.Contains(entry.Message, TraceIdentifier);
        }

        [TestMethod]
        public async Task TheExceptionDetailsAreHiddenInProduction()
        {
            var httpContext = CreateHttpContext();

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new InvalidOperationException("Connection string: secret"), CancellationToken.None);

            var problem = ReadProblem(httpContext);
            Assert.IsNull(ReadExtension(problem, AppProblemDetails.ExceptionTypeExtension));
            Assert.IsNull(ReadExtension(problem, AppProblemDetails.ExceptionMessageExtension));
        }

        [TestMethod]
        public async Task TheExceptionDetailsAreShownInDevelopment()
        {
            var httpContext = CreateHttpContext();

            await CreateHandler(Environments.Development).TryHandleAsync(httpContext, new InvalidOperationException("Database is down."), CancellationToken.None);

            var problem = ReadProblem(httpContext);
            Assert.AreEqual(nameof(InvalidOperationException), ReadExtension(problem, AppProblemDetails.ExceptionTypeExtension));
            Assert.AreEqual("Database is down.", ReadExtension(problem, AppProblemDetails.ExceptionMessageExtension));
            Assert.AreEqual(MockLocalization.Translate(Errors.Unexpected), problem.Detail);
        }

        [TestMethod]
        public async Task TheConfigurationDecidesOverTheEnvironment()
        {
            var shownInProduction = CreateHttpContext();
            var hiddenInDevelopment = CreateHttpContext();

            await CreateHandler(Environments.Production, false).TryHandleAsync(shownInProduction, new InvalidOperationException("Visible."), CancellationToken.None);
            await CreateHandler(Environments.Development, true).TryHandleAsync(hiddenInDevelopment, new InvalidOperationException("Hidden."), CancellationToken.None);

            Assert.AreEqual("Visible.", ReadExtension(ReadProblem(shownInProduction), AppProblemDetails.ExceptionMessageExtension));
            Assert.IsNull(ReadExtension(ReadProblem(hiddenInDevelopment), AppProblemDetails.ExceptionMessageExtension));
        }

        [TestMethod]
        public async Task AnAbortedRequestIsNeitherLoggedNorAnswered()
        {
            using var requestAborted = new CancellationTokenSource();
            var httpContext = CreateHttpContext();
            httpContext.RequestAborted = requestAborted.Token;
            await requestAborted.CancelAsync();

            var isHandled = await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new OperationCanceledException(), CancellationToken.None);

            Assert.IsTrue(isHandled);
            Assert.AreEqual(GlobalExceptionHandler.ClientClosedRequestStatusCode, httpContext.Response.StatusCode);
            Assert.AreEqual(0, httpContext.Response.Body.Length);
            Assert.IsEmpty(_logger.Entries);
        }

        [TestMethod]
        public async Task ACancellationWithoutAnAbortedRequestIsAnUnexpectedException()
        {
            var httpContext = CreateHttpContext();

            await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new OperationCanceledException(), CancellationToken.None);

            Assert.AreEqual(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
            Assert.AreEqual(LogLevel.Error, _logger.Entries.Single().Level);
        }

        [TestMethod]
        public async Task AStartedResponseIsNotHandled()
        {
            var httpContext = CreateHttpContext();
            var responseFeature = Substitute.For<IHttpResponseFeature>();
            responseFeature.HasStarted.Returns(true);
            httpContext.Features.Set(responseFeature);

            var isHandled = await CreateHandler(Environments.Production).TryHandleAsync(httpContext, new InvalidOperationException(), CancellationToken.None);

            Assert.IsFalse(isHandled);
            Assert.IsEmpty(_logger.Entries);
        }

        private GlobalExceptionHandler CreateHandler(string environmentName, bool? hideExceptionDetails = null)
        {
            var environment = Substitute.For<IWebHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName);
            var settings = new Dictionary<string, string>();
            if (hideExceptionDetails != null)
            {
                settings[GlobalExceptionHandler.HideExceptionDetailsPath] = hideExceptionDetails.Value ? "true" : "false";
            }

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            var problemDetailsService = new ServiceCollection()
                .AddProblemDetails(options => options.CustomizeProblemDetails = AppProblemDetails.AddTraceId)
                .BuildServiceProvider()
                .GetRequiredService<IProblemDetailsService>();
            return new GlobalExceptionHandler(MockLocalization.CreateTranslating(), problemDetailsService, _logger, environment, configuration);
        }

        private static DefaultHttpContext CreateHttpContext()
        {
            var httpContext = new DefaultHttpContext { TraceIdentifier = TraceIdentifier };
            httpContext.Request.Method = HttpMethods.Get;
            httpContext.Request.Path = "/Identity/Role/Get/1";
            httpContext.Response.Body = new MemoryStream();
            return httpContext;
        }

        private static HttpValidationProblemDetails ReadProblem(DefaultHttpContext httpContext)
        {
            httpContext.Response.Body.Position = 0;
            return JsonSerializer.Deserialize<HttpValidationProblemDetails>(httpContext.Response.Body, JsonSerializerOptions.Web);
        }

        private static string ReadExtension(HttpValidationProblemDetails problem, string name)
        {
            return problem.Extensions.TryGetValue(name, out var value) ? ((JsonElement)value).GetString() : null;
        }
    }
}