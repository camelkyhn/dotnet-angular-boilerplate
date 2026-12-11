using System;
using System.Linq;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Storage;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Initializers;
using Boilerplate.Tests.Mocks.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Initializers
{
    [TestClass]
    public sealed class SystemSeederTests : IDisposable
    {
        private DatabaseContext _context;
        private MockLogger<SystemSeeder> _logger;
        private SystemSeeder _seeder;

        [TestInitialize]
        public void InitializeSeeder()
        {
            var optionsBuilder = new DbContextOptionsBuilder<DatabaseContext>();
            optionsBuilder.UseInMemoryDatabase($"boilerplate-system-seeder-tests-{Guid.NewGuid():N}").AddDatabaseInterceptors();
            _context = new DatabaseContext(optionsBuilder.Options);
            _context.Initialize(MockAppSession.Create(), TimeProvider.System);
            _context.IsHistoryDisabled = true;
            _logger = new MockLogger<SystemSeeder>();
            _seeder = new SystemSeeder(_context, _logger);
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        [TestMethod]
        public void SeedCreatesEveryApplicationVariableWithItsDefaultValueTypeAndValidators()
        {
            _seeder.Seed();

            var applicationVariables = _context.ApplicationVariables.ToDictionary(x => x.Key);
            Assert.HasCount(3, applicationVariables);
            Assert.AreEqual("true", applicationVariables[Entities.ApplicationVariables.IsRegistrationEnabled].Value);
            Assert.AreEqual("false", applicationVariables[Entities.ApplicationVariables.IsMaintenanceModeEnabled].Value);
            Assert.AreEqual(VariableType.Boolean, applicationVariables[Entities.ApplicationVariables.IsMaintenanceModeEnabled].Type);
            var maintenanceMessage = applicationVariables[Entities.ApplicationVariables.MaintenanceMessage];
            Assert.AreEqual(string.Empty, maintenanceMessage.Value);
            Assert.AreEqual(VariableType.Text, maintenanceMessage.Type);
            Assert.IsTrue(maintenanceMessage.IsPublic);
            Assert.AreEqual(VariableValidatorType.MaxLength, maintenanceMessage.ValidatorList.Single().Type);
            Assert.AreEqual(MaxLengths.HugeText, maintenanceMessage.ValidatorList.Single().Value);
            CollectionAssert.AreEqual(new[]
            {
                $"The application variable '{Entities.ApplicationVariables.IsRegistrationEnabled}' was seeded.",
                $"The application variable '{Entities.ApplicationVariables.IsMaintenanceModeEnabled}' was seeded.",
                $"The application variable '{Entities.ApplicationVariables.MaintenanceMessage}' was seeded."
            }, _logger.Entries.Select(x => x.Message).ToArray());
            Assert.IsTrue(_logger.Entries.All(x => x.Level == LogLevel.Information));
        }

        [TestMethod]
        public void SeedKeepsTheChangedValuesUpdatesTheDefinitionsAndDoesNotDuplicateThem()
        {
            _context.ApplicationVariables.Add(new ApplicationVariable { Key = Entities.ApplicationVariables.IsRegistrationEnabled, Value = "false", Type = VariableType.Text, ValidatorList = [], CreationTime = DateTime.UtcNow });
            _context.SaveChanges();

            _seeder.Seed();
            _seeder.Seed();

            Assert.AreEqual(3, _context.ApplicationVariables.Count());
            var isRegistrationEnabled = _context.ApplicationVariables.Single(x => x.Key == Entities.ApplicationVariables.IsRegistrationEnabled);
            Assert.AreEqual("false", isRegistrationEnabled.Value);
            Assert.AreEqual(VariableType.Boolean, isRegistrationEnabled.Type);
            Assert.IsTrue(isRegistrationEnabled.IsPublic);
            Assert.AreEqual(VariableValidatorType.Required, isRegistrationEnabled.ValidatorList.Single().Type);
            Assert.AreEqual(1, _logger.Entries.Count(x => x.Message == $"The type, visibility and validators of the application variable '{Entities.ApplicationVariables.IsRegistrationEnabled}' were updated."));
            Assert.AreEqual(2, _logger.Entries.Count(x => x.Message.EndsWith("was seeded.", StringComparison.Ordinal)));
        }
    }
}