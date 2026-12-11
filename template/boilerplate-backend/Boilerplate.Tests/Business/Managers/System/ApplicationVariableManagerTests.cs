using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Managers.System
{
    [TestClass]
    public sealed class ApplicationVariableManagerTests
    {
        private static readonly int[] Numbers = [1, 2, 3];

        private ServiceMocks _mocks;
        private ApplicationVariableManager _manager;
        private List<ApplicationVariable> _applicationVariables;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _manager = _mocks.CreateApplicationVariableManager();
            _applicationVariables =
            [
                new ApplicationVariable { Id = 1, Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "false", Type = VariableType.Boolean, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.Required }] },
                new ApplicationVariable { Id = 2, Key = Entities.ApplicationVariables.IsMaintenanceModeEnabled, Value = "true", Type = VariableType.Boolean, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.Required }] },
                new ApplicationVariable { Id = 3, Key = Entities.ApplicationVariables.MaintenanceMessage, Value = "Back at noon.", Type = VariableType.Text, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.MinLength, Value = 5 }, new VariableValidator { Type = VariableValidatorType.MaxLength, Value = MaxLengths.HugeText }] },
                new ApplicationVariable { Id = 4, Key = "qa-PrivateVariable", Value = "Secret.", Type = VariableType.Text, IsPublic = false, ValidatorList = [] }
            ];
            _mocks.ApplicationVariableRepository.GetListAsSelectedAsync(Arg.Any<ApplicationVariableFilterDto>(), Arg.Any<Expression<Func<ApplicationVariable, ApplicationVariableDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call => _applicationVariables.Select(call.ArgAt<Expression<Func<ApplicationVariable, ApplicationVariableDto>>>(1).Compile()).ToList());
        }

        [TestMethod]
        [DataRow(Entities.ApplicationVariables.IsRegistrationEnabled, false)]
        [DataRow(Entities.ApplicationVariables.IsMaintenanceModeEnabled, true)]
        public async Task GetValueOrDefaultAsyncReadsTheBooleanValue(string key, bool isEnabled)
        {
            var value = await _manager.GetValueOrDefaultAsync<bool>(key);
            Assert.AreEqual(isEnabled, value);
        }

        [TestMethod]
        public async Task GetValueOrDefaultAsyncReturnsATextAsItIs()
        {
            var maintenanceMessage = await _manager.GetValueOrDefaultAsync<string>(Entities.ApplicationVariables.MaintenanceMessage);
            Assert.AreEqual("Back at noon.", maintenanceMessage);
        }

        [TestMethod]
        public async Task GetValueOrDefaultAsyncReadsAJsonValue()
        {
            _applicationVariables.Add(new ApplicationVariable { Id = 5, Key = "qa-Numbers", Value = "[1,2,3]", Type = VariableType.Text, ValidatorList = [] });

            var value = await _manager.GetValueOrDefaultAsync<int[]>("qa-Numbers");
            CollectionAssert.AreEqual(Numbers, value);
        }

        [TestMethod]
        public async Task GetValueOrDefaultAsyncReturnsTheDefaultOfAValueThatCannotBeRead()
        {
            var maintenanceMessage = await _manager.GetValueOrDefaultAsync(Entities.ApplicationVariables.MaintenanceMessage, true);
            Assert.IsTrue(maintenanceMessage);
        }

        [TestMethod]
        public async Task GetValueOrDefaultAsyncReturnsTheDefaultOfAMissingVariable()
        {
            _applicationVariables.RemoveAll(x => x.Key == Entities.ApplicationVariables.IsRegistrationEnabled);

            var isRegistrationEnabled = await _manager.GetValueOrDefaultAsync(Entities.ApplicationVariables.IsRegistrationEnabled, true);
            Assert.IsTrue(isRegistrationEnabled);
        }
    }
}