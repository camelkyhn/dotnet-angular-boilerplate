using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.WebAPI.Attributes;
using Boilerplate.WebAPI.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.WebAPI.Filters
{
    [TestClass]
    public sealed class MaintenanceModeFilterTests
    {
        private IApplicationVariableManager _applicationVariableManager;
        private IPermissionManager _permissionManager;
        private int _actionCount;

        [TestInitialize]
        public void Initialize()
        {
            _applicationVariableManager = Substitute.For<IApplicationVariableManager>();
            _permissionManager = Substitute.For<IPermissionManager>();
            _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        }

        [TestMethod]
        public async Task AChangeIsRefusedDuringTheMaintenance()
        {
            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => new MaintenanceModeFilter().OnActionExecutionAsync(CreateContext(HttpMethods.Post), Next));

            Assert.AreEqual(Errors.MaintenanceMode, exception.MessageKey);
            Assert.AreEqual(StatusCodes.Status503ServiceUnavailable, exception.StatusCode);
            Assert.AreEqual(0, _actionCount);
        }

        [TestMethod]
        [DataRow("GET")]
        [DataRow("HEAD")]
        [DataRow("OPTIONS")]
        public async Task AReadIsAllowedDuringTheMaintenance(string method)
        {
            await new MaintenanceModeFilter().OnActionExecutionAsync(CreateContext(method), Next);

            Assert.AreEqual(1, _actionCount);
            await _applicationVariableManager.DidNotReceiveWithAnyArgs().GetValueOrDefaultAsync<bool>(default, default, default);
        }

        [TestMethod]
        public async Task AnActionAllowedDuringTheMaintenanceIsNotRefused()
        {
            await new MaintenanceModeFilter().OnActionExecutionAsync(CreateContext(HttpMethods.Post, new AllowDuringMaintenanceAttribute()), Next);

            Assert.AreEqual(1, _actionCount);
        }

        [TestMethod]
        public async Task AUserWhoCanChangeTheApplicationVariablesCanMakeChangesDuringTheMaintenance()
        {
            _permissionManager.IsGrantedAsync(Arg.Any<ClaimsPrincipal>(), Permissions.SystemApplicationVariableCreateOrUpdate).Returns(true);

            await new MaintenanceModeFilter().OnActionExecutionAsync(CreateContext(HttpMethods.Post), Next);

            Assert.AreEqual(1, _actionCount);
        }

        [TestMethod]
        public async Task AChangeIsAllowedWhenTheMaintenanceIsOff()
        {
            _applicationVariableManager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsMaintenanceModeEnabled, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);

            await new MaintenanceModeFilter().OnActionExecutionAsync(CreateContext(HttpMethods.Delete), Next);

            Assert.AreEqual(1, _actionCount);
            await _permissionManager.DidNotReceiveWithAnyArgs().IsGrantedAsync(default, default);
        }

        private ActionExecutingContext CreateContext(string method, params object[] endpointMetadata)
        {
            var services = new ServiceCollection()
                .AddSingleton(_applicationVariableManager)
                .AddSingleton(_permissionManager)
                .BuildServiceProvider();
            var httpContext = new DefaultHttpContext { RequestServices = services };
            httpContext.Request.Method = method;
            var actionDescriptor = new ActionDescriptor { EndpointMetadata = new List<object>(endpointMetadata) };
            var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);
            return new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object>(), new object());
        }

        private Task<ActionExecutedContext> Next()
        {
            _actionCount++;
            return Task.FromResult<ActionExecutedContext>(null);
        }
    }
}