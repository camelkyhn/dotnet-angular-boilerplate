using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Helpers;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Middleware.Web;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Services
{
    [ScopedDependency]
    public class ServiceContext
    {
        public AppSession AppSession { get; }
        public IRealtimeNotifierService RealtimeNotifier { get; }
        public IMapper Mapper { get; }
        public ILocalizationHelper LocalizationHelper { get; }
        public IHttpContextAccessor HttpContextAccessor { get; }

        public ServiceContext(AppSession appSession,
            IRealtimeNotifierService realtimeNotifier,
            IMapper mapper,
            ILocalizationHelper localizationHelper,
            IHttpContextAccessor httpContextAccessor)
        {
            AppSession = appSession;
            RealtimeNotifier = realtimeNotifier;
            Mapper = mapper;
            LocalizationHelper = localizationHelper;
            HttpContextAccessor = httpContextAccessor;
        }
    }
}