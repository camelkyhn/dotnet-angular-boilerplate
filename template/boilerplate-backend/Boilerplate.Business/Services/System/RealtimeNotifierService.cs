using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Hubs;
using Boilerplate.Middleware.Attributes;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Boilerplate.Business.Services.System
{
    public interface IRealtimeNotifierService
    {
        /// <summary>Sends the data to all clients.</summary>
        Task SendAsync<TData>(string methodName, TData data, CancellationToken cancellationToken = default);

        /// <summary>Sends the data to the group.</summary>
        Task SendAsync<TData>(string groupName, string methodName, TData data, CancellationToken cancellationToken = default);

        Task SendToUserAsync<TData>(int userId, string methodName, TData data, CancellationToken cancellationToken = default);

        Task SendToUsersAsync<TData>(IReadOnlyCollection<int> userIdList, string methodName, TData data, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public partial class RealtimeNotifierService : IRealtimeNotifierService
    {
        private const int UserChunkSize = 1000;

        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<RealtimeNotifierService> _logger;

        public RealtimeNotifierService(IHubContext<NotificationHub> hubContext, ILogger<RealtimeNotifierService> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task SendAsync<TData>(string methodName, TData data, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync(methodName, data, cancellationToken);
            }
            catch (Exception exception)
            {
                LogSendingFailed(exception, methodName, data);
            }
        }

        public async Task SendAsync<TData>(string groupName, string methodName, TData data, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.Clients.Group(groupName).SendAsync(methodName, data, cancellationToken);
            }
            catch (Exception exception)
            {
                LogGroupSendingFailed(exception, groupName, methodName, data);
            }
        }

        public async Task SendToUserAsync<TData>(int userId, string methodName, TData data, CancellationToken cancellationToken = default)
        {
            try
            {
                await _hubContext.Clients.User(userId.ToString(CultureInfo.InvariantCulture)).SendAsync(methodName, data, cancellationToken);
            }
            catch (Exception exception)
            {
                LogUserSendingFailed(exception, userId, methodName, data);
            }
        }

        public async Task SendToUsersAsync<TData>(IReadOnlyCollection<int> userIdList, string methodName, TData data, CancellationToken cancellationToken = default)
        {
            foreach (var chunk in userIdList.Distinct().Select(x => x.ToString(CultureInfo.InvariantCulture)).Chunk(UserChunkSize))
            {
                try
                {
                    await _hubContext.Clients.Users(chunk).SendAsync(methodName, data, cancellationToken);
                }
                catch (Exception exception)
                {
                    LogUsersSendingFailed(exception, chunk.Length, methodName, data);
                }
            }
        }

        [LoggerMessage(Level = LogLevel.Error, Message = "SignalR message sending is failed! Method: '{MethodName}', Data: {Data}")]
        private partial void LogSendingFailed(Exception exception, string methodName, object data);

        [LoggerMessage(Level = LogLevel.Error, Message = "SignalR message sending is failed! Group: '{GroupName}', Method: '{MethodName}', Data: {Data}")]
        private partial void LogGroupSendingFailed(Exception exception, string groupName, string methodName, object data);

        [LoggerMessage(Level = LogLevel.Error, Message = "SignalR message sending is failed! User: {UserId}, Method: '{MethodName}', Data: {Data}")]
        private partial void LogUserSendingFailed(Exception exception, int userId, string methodName, object data);

        [LoggerMessage(Level = LogLevel.Error, Message = "SignalR message sending is failed! Users: {UserCount}, Method: '{MethodName}', Data: {Data}")]
        private partial void LogUsersSendingFailed(Exception exception, int userCount, string methodName, object data);
    }
}