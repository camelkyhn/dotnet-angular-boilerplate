using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Middleware.Web;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Services
{
    public abstract class Service
    {
        protected AppSession AppSession { get; }
        protected IRealtimeNotifierService RealtimeNotifier { get; }
        protected IMapper Mapper { get; }
        private readonly ILocalizationHelper _localizationHelper;
        private readonly IHttpContextAccessor _httpContextAccessor;

        protected ClaimsPrincipal CurrentUser => _httpContextAccessor.HttpContext?.User;
        protected HttpContext HttpContext => _httpContextAccessor.HttpContext;

        protected Service(ServiceContext serviceContext)
        {
            AppSession = serviceContext.AppSession;
            RealtimeNotifier = serviceContext.RealtimeNotifier;
            Mapper = serviceContext.Mapper;
            _localizationHelper = serviceContext.LocalizationHelper;
            _httpContextAccessor = serviceContext.HttpContextAccessor;
        }

        protected string L(string key, params object[] arguments)
        {
            return _localizationHelper.Localize(key, arguments);
        }

        protected async Task NotifyEntityChangeAsync<TKey>(string entityName, TKey entityId, EntityChangeAction action)
        {
            await RealtimeNotifier.SendAsync(Realtime.Group.Entity(entityName), Realtime.Method.EntityChange(entityName), new EntityChangeDto<TKey>
            {
                EntityId = entityId,
                Action = action
            });
        }

        protected async Task NotifyEntityChangesAsync<TKey>(string entityName, IEnumerable<TKey> entityIdList, EntityChangeAction action)
        {
            foreach (var entityId in entityIdList)
            {
                await NotifyEntityChangeAsync(entityName, entityId, action);
            }
        }
    }
}