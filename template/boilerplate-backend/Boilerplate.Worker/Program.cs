using System;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Extensions;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Middleware.Web;
using Boilerplate.Storage.Extensions;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;
using Boilerplate.Worker.Extensions;
using Boilerplate.Worker.Jobs;
using Boilerplate.Worker.Options;
using Boilerplate.Worker.Services;
using Boilerplate.Worker.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using StackExchange.Redis;

namespace Boilerplate.Worker
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.AddTelemetry();

            builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.Smtp));
            builder.Services.Configure<OutboxMailJobOptions>(builder.Configuration.GetSection(OutboxMailJobOptions.OutboxMailJob));
            builder.Services.Configure<UserRefreshTokenCleanupJobOptions>(builder.Configuration.GetSection(UserRefreshTokenCleanupJobOptions.UserRefreshTokenCleanupJob));
            builder.Services.Configure<OutboxMailCleanupJobOptions>(builder.Configuration.GetSection(OutboxMailCleanupJobOptions.OutboxMailCleanupJob));
            builder.Services.Configure<UserDeviceCleanupJobOptions>(builder.Configuration.GetSection(UserDeviceCleanupJobOptions.UserDeviceCleanupJob));
            builder.Services.Configure<UserLoginAttemptCleanupJobOptions>(builder.Configuration.GetSection(UserLoginAttemptCleanupJobOptions.UserLoginAttemptCleanupJob));
            builder.Services.Configure<FileRecordCleanupJobOptions>(builder.Configuration.GetSection(FileRecordCleanupJobOptions.FileRecordCleanupJob));
            builder.Services.Configure<EntityHistoryRecordCleanupJobOptions>(builder.Configuration.GetSection(EntityHistoryRecordCleanupJobOptions.EntityHistoryRecordCleanupJob));
#if ANNOUNCEMENTS
            builder.Services.Configure<AnnouncementJobOptions>(builder.Configuration.GetSection(AnnouncementJobOptions.AnnouncementJob));
#endif
            builder.Services.Configure<NotificationCleanupJobOptions>(builder.Configuration.GetSection(NotificationCleanupJobOptions.NotificationCleanupJob));
            builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection(FileStorageOptions.FileStorage));
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped(_ => new AppSession());
            builder.Services.AddDatabase(builder.Configuration.GetConnectionString("DatabaseConnection"));
            builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var redisOptions = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString("CacheConnection") ?? string.Empty);
                redisOptions.AbortOnConnectFail = false;
                redisOptions.ChannelPrefix = RedisChannel.Literal(Realtime.RedisChannelPrefix);
                return ConnectionMultiplexer.Connect(redisOptions);
            });
            builder.Services.AddSignalR().AddStackExchangeRedis();
            builder.Services.AddOptions<RedisOptions>().Configure<IConnectionMultiplexer>((options, connectionMultiplexer) => options.ConnectionFactory = _ => Task.FromResult(connectionMultiplexer));
            builder.Services.AddScoped<IRealtimeNotifierService, RealtimeNotifierService>();

            builder.Services.AddSingleton<IMapperConfiguration, MapperConfiguration>();
            builder.Services.AddScoped<IMapper, Mapper>();
            builder.Services.AddScoped<IOutboxMailRepository, OutboxMailRepository>();
            builder.Services.AddScoped<IUserRefreshTokenRepository, UserRefreshTokenRepository>();
            builder.Services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
            builder.Services.AddScoped<IUserLoginAttemptRepository, UserLoginAttemptRepository>();
            builder.Services.AddScoped<IFileRecordRepository, FileRecordRepository>();
            builder.Services.AddScoped<IEntityHistoryRecordRepository, EntityHistoryRecordRepository>();
#if ANNOUNCEMENTS
            builder.Services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
            builder.Services.AddScoped<IAnnouncementFileRecordRepository, AnnouncementFileRecordRepository>();
#endif
            builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
            builder.Services.AddScoped<IMailService, MailService>();
            builder.Services.AddSingleton<IFileStore, FileStore>();
            builder.Services.AddSingleton<JobMetrics>();

            builder.Services.AddRecurringJob<OutboxMailJob>();
            builder.Services.AddRecurringJob<UserRefreshTokenCleanupJob>();
            builder.Services.AddRecurringJob<OutboxMailCleanupJob>();
            builder.Services.AddRecurringJob<UserDeviceCleanupJob>();
            builder.Services.AddRecurringJob<UserLoginAttemptCleanupJob>();
            builder.Services.AddRecurringJob<FileRecordCleanupJob>();
            builder.Services.AddRecurringJob<EntityHistoryRecordCleanupJob>();
#if ANNOUNCEMENTS
            builder.Services.AddRecurringJob<AnnouncementJob>();
#endif
            builder.Services.AddRecurringJob<NotificationCleanupJob>();

            builder.Build().Run();
        }
    }
}