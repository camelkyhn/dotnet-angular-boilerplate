using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Boilerplate.Middleware.System
{
    public class EntityHistoryRecordEntry
    {
        public List<PropertyEntry> TemporaryProperties { get; } = new();
        public bool HasTemporaryProperties => TemporaryProperties.Count != 0;

        public string EntityName { get; init; }
        public string EntityId { get; set; }
        public EntityChangeAction EntityChangeAction { get; init; }
        public Dictionary<string, EntityPropertyChange> EntityPropertyChangeDictionary { get; } = new();

        public EntityHistoryRecord ToEntityHistoryRecord(int? userId, DateTime dateTime)
        {
            return new EntityHistoryRecord
            {
                EntityName = EntityName,
                EntityId = EntityId,
                EntityChangeAction = EntityChangeAction,
                EntityPropertyChangeDictionary = JsonSerializer.Serialize(EntityPropertyChangeDictionary),
                UserId = userId,
                DateTime = dateTime
            };
        }
    }
}
