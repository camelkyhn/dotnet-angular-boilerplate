using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System;
using Microsoft.Extensions.Logging;

namespace Boilerplate.Storage.Initializers
{
    public partial class SystemSeeder
    {
        private readonly DateTime _now = DateTime.UtcNow;

        private readonly DatabaseContext _dbContext;
        private readonly ILogger<SystemSeeder> _logger;
        private int? _creatorUserId;
        private Dictionary<string, ApplicationVariable> _applicationVariables;

        public SystemSeeder(DatabaseContext dbContext, ILogger<SystemSeeder> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public void Seed()
        {
            SeedApplicationVariables();
        }

        private void SeedApplicationVariables()
        {
            _creatorUserId = _dbContext.Users.Where(x => x.UserName == Entities.Users.AdminUserName).Select(x => (int?)x.Id).FirstOrDefault();
            _applicationVariables = _dbContext.ApplicationVariables.ToDictionary(x => x.Key);

            SeedApplicationVariable(Entities.ApplicationVariables.IsRegistrationEnabled, VariableType.Boolean, JsonSerializer.Serialize(true), true, [new VariableValidator { Type = VariableValidatorType.Required }]);
            SeedApplicationVariable(Entities.ApplicationVariables.IsMaintenanceModeEnabled, VariableType.Boolean, JsonSerializer.Serialize(false), true, [new VariableValidator { Type = VariableValidatorType.Required }]);
            SeedApplicationVariable(Entities.ApplicationVariables.MaintenanceMessage, VariableType.Text, string.Empty, true, [new VariableValidator { Type = VariableValidatorType.MaxLength, Value = MaxLengths.HugeText }]);
        }

        private void SeedApplicationVariable(string key, VariableType type, string defaultValue, bool isPublic, List<VariableValidator> validatorList)
        {
            if (!_applicationVariables.TryGetValue(key, out var applicationVariable))
            {
                _dbContext.ApplicationVariables.Add(new ApplicationVariable
                {
                    Key = key,
                    Value = defaultValue,
                    Type = type,
                    IsPublic = isPublic,
                    ValidatorList = validatorList,
                    CreationTime = _now,
                    CreatorUserId = _creatorUserId
                });
                _dbContext.SaveChanges();
                LogApplicationVariableSeeded(key);
                return;
            }

            if (applicationVariable.Type == type && applicationVariable.IsPublic == isPublic && AreEqual(applicationVariable.ValidatorList, validatorList))
            {
                return;
            }

            applicationVariable.Type = type;
            applicationVariable.IsPublic = isPublic;
            applicationVariable.ValidatorList = validatorList;
            applicationVariable.LastModificationTime = _now;
            applicationVariable.LastModifierUserId = _creatorUserId;
            _dbContext.SaveChanges();
            LogApplicationVariableUpdated(key);
        }

        private static bool AreEqual(List<VariableValidator> validatorList, List<VariableValidator> otherValidatorList)
        {
            return validatorList.Count == otherValidatorList.Count && validatorList.Zip(otherValidatorList).All(x => x.First.Type == x.Second.Type && x.First.Value == x.Second.Value);
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "The application variable '{Key}' was seeded.")]
        private partial void LogApplicationVariableSeeded(string key);

        [LoggerMessage(Level = LogLevel.Information, Message = "The type, visibility and validators of the application variable '{Key}' were updated.")]
        private partial void LogApplicationVariableUpdated(string key);
    }
}