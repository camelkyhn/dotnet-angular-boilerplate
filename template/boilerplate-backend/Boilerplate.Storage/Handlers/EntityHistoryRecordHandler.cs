using System;
using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace Boilerplate.Storage.Handlers
{
    internal sealed class EntityHistoryRecordHandler
    {
        private readonly DatabaseContext _context;
        private readonly int? _userId;
        private readonly DateTime _now;
        private readonly List<EntityHistoryRecordEntry> _pendingEntries;

        private EntityHistoryRecordHandler(DatabaseContext context, int? userId, DateTime now, List<EntityHistoryRecordEntry> pendingEntries)
        {
            _context = context;
            _userId = userId;
            _now = now;
            _pendingEntries = pendingEntries;
        }

        public bool HasPendingRecords => _pendingEntries.Count != 0;

        public static EntityHistoryRecordHandler CaptureAndReturnHandler(DatabaseContext context)
        {
            var userId = context.CurrentUserId;
            var now = context.SaveTime;
            var entries = new List<EntityHistoryRecordEntry>();
            foreach (var entry in context.ChangeTracker.Entries())
            {
                var entityHistoryRecordEntry = CreateEntry(entry);
                if (entityHistoryRecordEntry != null)
                {
                    entries.Add(entityHistoryRecordEntry);
                }
            }

            foreach (var entry in entries.Where(entry => !entry.HasTemporaryProperties))
            {
                context.EntityHistoryRecords.Add(entry.ToEntityHistoryRecord(userId, now));
            }

            return new EntityHistoryRecordHandler(context, userId, now, entries.Where(entry => entry.HasTemporaryProperties).ToList());
        }

        public List<EntityHistoryRecord> CreatePendingRecords()
        {
            var entityHistoryRecords = new List<EntityHistoryRecord>(_pendingEntries.Count);
            foreach (var entityHistoryRecordEntry in _pendingEntries)
            {
                foreach (var property in entityHistoryRecordEntry.TemporaryProperties)
                {
                    if (property.Metadata.IsPrimaryKey())
                    {
                        entityHistoryRecordEntry.EntityId = property.CurrentValue?.ToString();
                    }
                    else
                    {
                        entityHistoryRecordEntry.EntityPropertyChangeDictionary[property.Metadata.Name] = new EntityPropertyChange
                        {
                            NewValue = property.CurrentValue
                        };
                    }
                }

                entityHistoryRecords.Add(entityHistoryRecordEntry.ToEntityHistoryRecord(_userId, _now));
            }

            return entityHistoryRecords;
        }

        public (string Sql, List<object> Parameters) CreatePendingInsertCommand()
        {
            var entityHistoryRecords = CreatePendingRecords();
            var entityType = _context.Model.FindEntityType(typeof(EntityHistoryRecord));
            var table = StoreObjectIdentifier.Table(entityType.GetTableName(), entityType.GetSchema());
            var sqlGenerationHelper = _context.GetService<ISqlGenerationHelper>();
            var columnNames = string.Join(", ", new[]
            {
                nameof(EntityHistoryRecord.EntityId),
                nameof(EntityHistoryRecord.EntityName),
                nameof(EntityHistoryRecord.EntityChangeAction),
                nameof(EntityHistoryRecord.EntityPropertyChangeDictionary),
                nameof(EntityHistoryRecord.UserId),
                nameof(EntityHistoryRecord.DateTime)
            }.Select(propertyName => sqlGenerationHelper.DelimitIdentifier(entityType.FindProperty(propertyName).GetColumnName(table))));
            var parameters = new List<object>(entityHistoryRecords.Count * 6);
            var rows = new List<string>(entityHistoryRecords.Count);
            foreach (var entityHistoryRecord in entityHistoryRecords)
            {
                var index = parameters.Count;
                rows.Add($"({{{index}}}, {{{index + 1}}}, {{{index + 2}}}, CAST({{{index + 3}}} AS jsonb), {{{index + 4}}}, {{{index + 5}}})");
                parameters.Add(entityHistoryRecord.EntityId);
                parameters.Add(entityHistoryRecord.EntityName);
                parameters.Add((int)entityHistoryRecord.EntityChangeAction);
                parameters.Add(entityHistoryRecord.EntityPropertyChangeDictionary);
                parameters.Add(entityHistoryRecord.UserId);
                parameters.Add(entityHistoryRecord.DateTime);
            }

            return ($"INSERT INTO {sqlGenerationHelper.DelimitIdentifier(table.Name, table.Schema)} ({columnNames}) VALUES {string.Join(", ", rows)}", parameters);
        }

        private static EntityHistoryRecordEntry CreateEntry(EntityEntry entry)
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                return null;
            }

            var trackableEntity = EntityConfiguration.FindTrackableEntity(entry.Metadata.ClrType.Name);
            if (trackableEntity == null)
            {
                return null;
            }

            if (entry.State == EntityState.Modified && !entry.Properties.Any(property => !trackableEntity.IgnoredProperties.Contains(property.Metadata.Name) && IsChanged(property)))
            {
                return null;
            }

            var entityChangeAction = GetEntityChangeAction(entry);
            var entityHistoryRecordEntry = new EntityHistoryRecordEntry
            {
                EntityName = entry.Metadata.ClrType.Name,
                EntityChangeAction = entityChangeAction
            };
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.IsPrimaryKey())
                {
                    if (property.IsTemporary)
                    {
                        entityHistoryRecordEntry.TemporaryProperties.Add(property);
                    }
                    else
                    {
                        entityHistoryRecordEntry.EntityId = property.CurrentValue?.ToString();
                    }

                    continue;
                }

                if (entityChangeAction == EntityChangeAction.Deleted || trackableEntity.IgnoredProperties.Contains(property.Metadata.Name))
                {
                    continue;
                }

                if (property.IsTemporary)
                {
                    entityHistoryRecordEntry.TemporaryProperties.Add(property);
                    continue;
                }

                if (entityChangeAction == EntityChangeAction.Created)
                {
                    entityHistoryRecordEntry.EntityPropertyChangeDictionary[property.Metadata.Name] = new EntityPropertyChange
                    {
                        NewValue = property.CurrentValue
                    };
                }
                else if (IsChanged(property))
                {
                    entityHistoryRecordEntry.EntityPropertyChangeDictionary[property.Metadata.Name] = new EntityPropertyChange
                    {
                        OldValue = property.OriginalValue,
                        NewValue = property.CurrentValue
                    };
                }
            }

            return entityHistoryRecordEntry;
        }

        private static bool IsChanged(PropertyEntry property)
        {
            return property.IsModified && !property.Metadata.GetValueComparer().Equals(property.OriginalValue, property.CurrentValue);
        }

        private static EntityChangeAction GetEntityChangeAction(EntityEntry entry)
        {
            if (entry.State == EntityState.Added)
            {
                return EntityChangeAction.Created;
            }

            if (entry.State == EntityState.Deleted)
            {
                return EntityChangeAction.Deleted;
            }

            return entry.IsSoftDeleted() ? EntityChangeAction.Deleted : EntityChangeAction.Updated;
        }
    }
}