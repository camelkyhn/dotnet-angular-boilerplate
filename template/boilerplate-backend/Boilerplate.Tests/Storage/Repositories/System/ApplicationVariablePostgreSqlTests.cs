using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Repositories.System
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class ApplicationVariablePostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private static readonly VariableValidatorType[] MaintenanceMessageValidatorTypes = [VariableValidatorType.MinLength, VariableValidatorType.MaxLength];
        private static readonly int?[] MaintenanceMessageValidatorValues = [5, MaxLengths.HugeText];

        private ApplicationVariableRepository _repository;

        [TestInitialize]
        public async Task InitializeRepositoryAsync()
        {
            _repository = new ApplicationVariableRepository(Context, MockMapper.Create(Session));
            Context.ApplicationVariables.AddRange(
                new ApplicationVariable { Key = Entities.ApplicationVariables.MaintenanceMessage, Value = "Back at noon.", Type = VariableType.Text, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.MinLength, Value = 5 }, new VariableValidator { Type = VariableValidatorType.MaxLength, Value = MaxLengths.HugeText }] },
                new ApplicationVariable { Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "true", Type = VariableType.Boolean, IsPublic = true, ValidatorList = [new VariableValidator { Type = VariableValidatorType.Required }] },
                new ApplicationVariable { Key = "qa-PrivateVariable", Value = string.Empty, Type = VariableType.Text, ValidatorList = [] });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
        }

        [TestMethod]
        public async Task GetListAsyncSortsByTheKeyWhenNoSortingIsRequested()
        {
            var filter = new ApplicationVariableFilterDto { IsAllData = true };

            var applicationVariables = await _repository.GetListAsync(filter);

            CollectionAssert.AreEqual(new List<string> { Entities.ApplicationVariables.IsRegistrationEnabled, Entities.ApplicationVariables.MaintenanceMessage, "qa-PrivateVariable" }, applicationVariables.Select(x => x.Key).ToList());
            Assert.AreEqual(3, filter.TotalCount);
        }

        [TestMethod]
        public async Task GetListAsyncHonorsTheRequestedSort()
        {
            var applicationVariables = await _repository.GetListAsync(new ApplicationVariableFilterDto { SortBy = "Id desc", IsAllData = true });

            CollectionAssert.AreEqual(new List<string> { "qa-PrivateVariable", Entities.ApplicationVariables.IsRegistrationEnabled, Entities.ApplicationVariables.MaintenanceMessage }, applicationVariables.Select(x => x.Key).ToList());
        }

        [TestMethod]
        public async Task GetListAsyncReturnsOnlyTheVariableWithTheExactKey()
        {
            var applicationVariables = await _repository.GetListAsync(new ApplicationVariableFilterDto { Key = Entities.ApplicationVariables.MaintenanceMessage, IsAllData = true });

            Assert.AreEqual("Back at noon.", applicationVariables.Single().Value);
            var result = await _repository.GetListAsync(new ApplicationVariableFilterDto { Key = "Maintenance", IsAllData = true });
            Assert.IsEmpty(result);
        }

        [TestMethod]
        public async Task TheValidatorListIsStoredAsJsonAndReadBackInItsOrder()
        {
            var json = await Context.Database.SqlQueryRaw<string>($"SELECT \"{nameof(ApplicationVariable.ValidatorList)}\"::text AS \"Value\" FROM \"{Areas.System}\".\"{nameof(ApplicationVariable)}\" WHERE \"{nameof(ApplicationVariable.Key)}\" = {{0}}", Entities.ApplicationVariables.MaintenanceMessage).SingleAsync();
            var applicationVariables = await _repository.GetListAsSelectedAsync(new ApplicationVariableFilterDto { IsAllData = true }, MockMapper.Create(Session).GetProjection<ApplicationVariable, ApplicationVariableDto>());

            StringAssert.StartsWith(json, "[{");
            var maintenanceMessage = applicationVariables.Single(x => x.Key == Entities.ApplicationVariables.MaintenanceMessage);
            CollectionAssert.AreEqual(MaintenanceMessageValidatorTypes, maintenanceMessage.ValidatorList.Select(x => x.Type).ToArray());
            CollectionAssert.AreEqual(MaintenanceMessageValidatorValues, maintenanceMessage.ValidatorList.Select(x => x.Value).ToArray());
            Assert.IsNull(applicationVariables.Single(x => x.Key == Entities.ApplicationVariables.IsRegistrationEnabled).ValidatorList.Single().Value);
            Assert.IsEmpty(applicationVariables.Single(x => x.Key == "qa-PrivateVariable").ValidatorList);
        }
    }
}