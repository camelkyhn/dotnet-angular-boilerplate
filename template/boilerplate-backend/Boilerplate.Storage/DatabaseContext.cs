#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Web;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Handlers;

namespace Boilerplate.Storage
{
    public class DatabaseContext : DbContext
    {
        private readonly List<Func<Task>> _committedActions = [];
        private AppSession _appSession;
        private TimeProvider _timeProvider;
        private DateTime? _saveTime;

        public DbSet<EntityHistoryRecord> EntityHistoryRecords { get; set; }
        public DbSet<FileRecord> FileRecords { get; set; }

#if GEO
        public DbSet<Address> Addresses { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<State> States { get; set; }
#endif

        public DbSet<ApplicationVariable> ApplicationVariables { get; set; }
#if ANNOUNCEMENTS
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<AnnouncementFileRecord> AnnouncementFileRecords { get; set; }
#endif
        public DbSet<OutboxMail> OutboxMails { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationPreference> NotificationPreferences { get; set; }

        public DbSet<Permission> Permissions { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<UserRecoveryCode> UserRecoveryCodes { get; set; }
        public DbSet<UserRefreshToken> UserRefreshTokens { get; set; }
        public DbSet<UserDevice> UserDevices { get; set; }
#if EXTERNAL_LOGIN
        public DbSet<UserLogin> UserLogins { get; set; }
#endif
        public DbSet<UserLoginAttempt> UserLoginAttempts { get; set; }
#if IMPERSONATION
        public DbSet<UserImpersonation> UserImpersonations { get; set; }
#endif
        public DbSet<UserRole> UserRoles { get; set; }

        public bool IsHistoryDisabled { get; set; }

        internal int? CurrentUserId => _appSession.UserId;
        internal DateTime SaveTime => _saveTime ?? _timeProvider.GetUtcNow().UtcDateTime;

        public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
        {
        }

        public void Initialize(AppSession appSession, TimeProvider timeProvider)
        {
            _appSession = appSession;
            _timeProvider = timeProvider;
            IsHistoryDisabled = false;
            _committedActions.Clear();
        }

        public async Task RunAfterCommitAsync(Func<Task> action)
        {
            if (Database.CurrentTransaction == null)
            {
                await action();
                return;
            }

            _committedActions.Add(action);
        }

        internal async Task RunCommittedActionsAsync()
        {
            var actions = _committedActions.ToList();
            _committedActions.Clear();
            foreach (var action in actions)
            {
                await action();
            }
        }

        internal void ClearCommittedActions()
        {
            _committedActions.Clear();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.AddAuditedUserRelations();
            modelBuilder.AddSearchIndexes();
            // BRIN keeps the chronologically inserted history time index tiny for the retention cleanup.
            modelBuilder.Entity<EntityHistoryRecord>().HasIndex(x => x.DateTime).HasMethod("brin");
            // The partial index covers only pending mails, so the claim query stays fast while sent and failed mails pile up.
            modelBuilder.Entity<OutboxMail>().HasIndex(x => x.NextAttemptTime).HasFilter($"\"{nameof(OutboxMail.SentTime)}\" IS NULL AND \"{nameof(OutboxMail.FailureTime)}\" IS NULL");
            modelBuilder.Entity<ApplicationVariable>().ComplexCollection(x => x.ValidatorList, x => x.ToJson());
        }

        public override int SaveChanges()
        {
            _saveTime = _timeProvider.GetUtcNow().UtcDateTime;
            try
            {
                var entityHistoryRecordHandler = CaptureEntityHistoryAndReturnHandler();
                if (entityHistoryRecordHandler == null)
                {
                    return base.SaveChanges();
                }

                if (!Database.IsRelational())
                {
                    var result = base.SaveChanges();
                    EntityHistoryRecords.AddRange(entityHistoryRecordHandler.CreatePendingRecords());
                    base.SaveChanges();
                    return result;
                }

                using var transaction = Database.CurrentTransaction == null ? Database.BeginTransaction() : null;
                var relationalResult = base.SaveChanges(false);
                var insertCommand = entityHistoryRecordHandler.CreatePendingInsertCommand();
                Database.ExecuteSqlRaw(insertCommand.Sql, insertCommand.Parameters);
                transaction?.Commit();
                ChangeTracker.AcceptAllChanges();
                return relationalResult;
            }
            finally
            {
                _saveTime = null;
            }
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new())
        {
            _saveTime = _timeProvider.GetUtcNow().UtcDateTime;
            try
            {
                var entityHistoryRecordHandler = CaptureEntityHistoryAndReturnHandler();
                if (entityHistoryRecordHandler == null)
                {
                    return await base.SaveChangesAsync(cancellationToken);
                }

                if (!Database.IsRelational())
                {
                    var result = await base.SaveChangesAsync(cancellationToken);
                    EntityHistoryRecords.AddRange(entityHistoryRecordHandler.CreatePendingRecords());
                    await base.SaveChangesAsync(cancellationToken);
                    return result;
                }

                await using var transaction = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(cancellationToken) : null;
                var relationalResult = await base.SaveChangesAsync(false, cancellationToken);
                var insertCommand = entityHistoryRecordHandler.CreatePendingInsertCommand();
                await Database.ExecuteSqlRawAsync(insertCommand.Sql, insertCommand.Parameters, cancellationToken);
                if (transaction != null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                ChangeTracker.AcceptAllChanges();
                return relationalResult;
            }
            finally
            {
                _saveTime = null;
            }
        }

        private EntityHistoryRecordHandler CaptureEntityHistoryAndReturnHandler()
        {
            if (IsHistoryDisabled)
            {
                return null;
            }

            var entityHistoryRecordHandler = EntityHistoryRecordHandler.CaptureAndReturnHandler(this);
            return entityHistoryRecordHandler.HasPendingRecords ? entityHistoryRecordHandler : null;
        }
    }
}