using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class ApplicationVariableServiceTests
    {
        private static readonly string[] Values = ["false", "true", "Back at noon."];

        private ServiceMocks _mocks;
        private ApplicationVariableService _service;
        private List<ApplicationVariable> _applicationVariables;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateApplicationVariableService();
            _applicationVariables =
            [
                new ApplicationVariable { Id = 1, Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "false", Type = VariableType.Boolean, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.Required }] },
                new ApplicationVariable { Id = 2, Key = Entities.ApplicationVariables.IsMaintenanceModeEnabled, Value = "true", Type = VariableType.Boolean, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.Required }] },
                new ApplicationVariable { Id = 3, Key = Entities.ApplicationVariables.MaintenanceMessage, Value = "Back at noon.", Type = VariableType.Text, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.MinLength, Value = 5 }, new VariableValidator { Type = VariableValidatorType.MaxLength, Value = MaxLengths.HugeText }] },
                new ApplicationVariable { Id = 4, Key = "qa-PrivateVariable", Value = "Secret.", Type = VariableType.Text, IsPublic = false, ValidatorList = [] }
            ];
            _mocks.ApplicationVariableRepository.GetListAsSelectedAsync(Arg.Any<ApplicationVariableFilterDto>(), Arg.Any<Expression<Func<ApplicationVariable, ApplicationVariableDto>>>(), Arg.Any<CancellationToken>())
                .Returns(call => _applicationVariables.Select(call.ArgAt<Expression<Func<ApplicationVariable, ApplicationVariableDto>>>(1).Compile()).ToList());
            _mocks.ApplicationVariableRepository.GetAsync(Arg.Any<short>(), Arg.Any<CancellationToken>()).Returns(call => _applicationVariables.FirstOrDefault(x => x.Id == call.Arg<short>()));
            _mocks.ApplicationVariableRepository.UpdateAsync(Arg.Any<ApplicationVariable>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<ApplicationVariable>());
        }

        [TestMethod]
        public async Task GetPublicListAsyncLoadsTheVariablesOnceAndReturnsOnlyThePublicOnes()
        {
            var result = await _service.GetPublicListAsync();

            CollectionAssert.AreEqual(Values, result.Select(x => x.Value).ToArray());
            await _mocks.CacheStore.Received(1).SetAsync(Cache.Lists.ApplicationVariable, Arg.Is<List<ApplicationVariableDto>>(x => x.Count == 4), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task GetPublicListAsyncReadsTheCachedVariablesWithoutTheDatabase()
        {
            _mocks.CacheStore.GetAsync<List<ApplicationVariableDto>>(Cache.Lists.ApplicationVariable, Arg.Any<CancellationToken>())
                .Returns([new ApplicationVariableDto { Id = 1, Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "true", IsPublic = true }]);

            var result = await _service.GetPublicListAsync();

            Assert.AreEqual("true", result.Single().Value);
            await _mocks.ApplicationVariableRepository.DidNotReceiveWithAnyArgs().GetListAsSelectedAsync<ApplicationVariableDto>(default, default, default);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncSavesTheTrimmedValueClearsTheCacheAndTellsEveryClient()
        {
            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateApplicationVariableDto { Id = 3, Value = "  Back at one.  " });

            Assert.AreEqual("Back at one.", result.Value);
            await _mocks.ApplicationVariableRepository.Received(1).UpdateAsync(Arg.Is<ApplicationVariable>(x => x.Id == 3 && x.Value == "Back at one."), Arg.Any<CancellationToken>());
            await _mocks.CacheStore.Received(1).RemoveAsync(Cache.Lists.ApplicationVariable, CancellationToken.None);
            await _mocks.RealtimeNotifier.Received(1).SendAsync(Realtime.Method.EntityChange(nameof(ApplicationVariable)), Arg.Is<EntityChangeDto<short>>(x => x.EntityId == 3 && x.Action == EntityChangeAction.Updated), CancellationToken.None);
        }

        [TestMethod]
        [DataRow((short)1, "yes", Errors.InvalidApplicationVariableValue)]
        [DataRow((short)1, "True", Errors.InvalidApplicationVariableValue)]
        [DataRow((short)1, "null", Errors.InvalidApplicationVariableValue)]
        [DataRow((short)2, " ", Errors.RequiredField)]
        [DataRow((short)3, "Soon", Errors.InvalidApplicationVariableValue)]
        public async Task CreateOrUpdateAsyncRejectsAValueThatBreaksTheTypeOrAValidator(short id, string value, string error)
        {
            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateApplicationVariableDto { Id = id, Value = value }));

            CollectionAssert.AreEqual(new[] { error }, exception.FieldErrors[nameof(CreateOrUpdateApplicationVariableDto.Value)]);
            await _mocks.ApplicationVariableRepository.DidNotReceiveWithAnyArgs().UpdateAsync(Arg.Any<ApplicationVariable>(), default);
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRejectsATextLongerThanItsMaximumLength()
        {
            await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateApplicationVariableDto { Id = 3, Value = new string('a', MaxLengths.HugeText + 1) }));
        }

        [TestMethod]
        [DataRow((short)3, "")]
        [DataRow((short)4, "a")]
        public async Task CreateOrUpdateAsyncAcceptsAnEmptyOptionalTextAndAVariableWithoutValidators(short id, string value)
        {
            var result = await _service.CreateOrUpdateAsync(new CreateOrUpdateApplicationVariableDto { Id = id, Value = value });

            Assert.AreEqual(value, result.Value);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow((short)9)]
        public async Task CreateOrUpdateAsyncCannotCreateAVariable(short? id)
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.CreateOrUpdateAsync(new CreateOrUpdateApplicationVariableDto { Id = id, Value = "true" }));

            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<short>>(default, default, default);
        }
    }
}