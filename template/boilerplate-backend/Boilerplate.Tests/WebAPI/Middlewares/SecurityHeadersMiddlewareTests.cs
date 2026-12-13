using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Boilerplate.WebAPI.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.WebAPI.Middlewares
{
    [TestClass]
    public sealed class SecurityHeadersMiddlewareTests
    {
        [TestMethod]
        public async Task AnApiResponseGetsTheSecurityHeaders()
        {
            var (context, responseFeature) = CreateContext("/Identity/Role/GetList");

            await new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);
            await responseFeature.StartAsync();

            Assert.AreEqual(SecurityHeadersMiddleware.NoSniff, context.Response.Headers.XContentTypeOptions.ToString());
            Assert.AreEqual(SecurityHeadersMiddleware.ReferrerPolicy, context.Response.Headers["Referrer-Policy"].ToString());
            Assert.AreEqual(SecurityHeadersMiddleware.ContentSecurityPolicy, context.Response.Headers.ContentSecurityPolicy.ToString());
        }

        [TestMethod]
        public async Task TheHeadersSurviveAResponseClearedByTheExceptionHandler()
        {
            var (context, responseFeature) = CreateContext("/Identity/Role/GetList");

            await new SecurityHeadersMiddleware(next =>
            {
                next.Response.Headers.ContentSecurityPolicy = "cleared";
                next.Response.Headers.Clear();
                return Task.CompletedTask;
            }).InvokeAsync(context);
            await responseFeature.StartAsync();

            Assert.AreEqual(SecurityHeadersMiddleware.ContentSecurityPolicy, context.Response.Headers.ContentSecurityPolicy.ToString());
            Assert.AreEqual(SecurityHeadersMiddleware.NoSniff, context.Response.Headers.XContentTypeOptions.ToString());
        }

        [TestMethod]
        public async Task TheSwaggerUiIsNotRestrictedByTheContentSecurityPolicy()
        {
            var (context, responseFeature) = CreateContext("/swagger/index.html");

            await new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);
            await responseFeature.StartAsync();

            Assert.IsFalse(context.Response.Headers.ContainsKey("Content-Security-Policy"));
            Assert.AreEqual(SecurityHeadersMiddleware.NoSniff, context.Response.Headers.XContentTypeOptions.ToString());
        }

        private static (DefaultHttpContext Context, StartableResponseFeature ResponseFeature) CreateContext(string path)
        {
            var context = new DefaultHttpContext();
            var responseFeature = new StartableResponseFeature();
            context.Features.Set<IHttpResponseFeature>(responseFeature);
            context.Request.Path = path;
            return (context, responseFeature);
        }

        private sealed class StartableResponseFeature : HttpResponseFeature
        {
            private readonly List<(Func<object, Task> Callback, object State)> _onStartingCallbacks = [];

            public override void OnStarting(Func<object, Task> callback, object state)
            {
                _onStartingCallbacks.Add((callback, state));
            }

            public async Task StartAsync()
            {
                foreach (var (callback, state) in _onStartingCallbacks)
                {
                    await callback(state);
                }
            }
        }
    }
}