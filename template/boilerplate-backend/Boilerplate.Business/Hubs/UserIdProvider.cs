using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.SignalR;

namespace Boilerplate.Business.Hubs
{
    public class UserIdProvider : IUserIdProvider
    {
        public string GetUserId(HubConnectionContext connection)
        {
            return connection.User?.FindFirst(Claims.Id)?.Value;
        }
    }
}