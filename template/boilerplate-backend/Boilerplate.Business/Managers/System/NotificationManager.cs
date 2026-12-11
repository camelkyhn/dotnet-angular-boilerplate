using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Repositories.System;

namespace Boilerplate.Business.Managers.System
{
    public interface INotificationManager
    {
        Task<NotificationDto> CreateAsync(CreateOrUpdateNotificationDto dto, CancellationToken cancellationToken = default);

        Task<NotificationPreferenceDto> GetPreferenceAsync(int userId, NotificationType type, CancellationToken cancellationToken = default);

        NotificationPreferenceDto CreatePreferenceDto(int userId, NotificationType type, NotificationPreference entity);
    }

    [ScopedDependency]
    public class NotificationManager : INotificationManager
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly INotificationPreferenceRepository _notificationPreferenceRepository;
        private readonly IRealtimeNotifierService _realtimeNotifier;
        private readonly IMapper _mapper;
        private readonly TimeProvider _timeProvider;

        public NotificationManager(INotificationRepository notificationRepository, INotificationPreferenceRepository notificationPreferenceRepository, IRealtimeNotifierService realtimeNotifier, IMapper mapper, TimeProvider timeProvider)
        {
            _notificationRepository = notificationRepository;
            _notificationPreferenceRepository = notificationPreferenceRepository;
            _realtimeNotifier = realtimeNotifier;
            _mapper = mapper;
            _timeProvider = timeProvider;
        }

        public async Task<NotificationDto> CreateAsync(CreateOrUpdateNotificationDto dto, CancellationToken cancellationToken = default)
        {
            var entity = _mapper.Map<Notification>(dto);
            entity.CreationTime = _timeProvider.GetUtcNow().UtcDateTime;
            var newEntity = await _notificationRepository.CreateAsync(entity, cancellationToken);

            await _notificationRepository.RunAfterCommitAsync(() => _realtimeNotifier.SendToUserAsync(newEntity.UserId, Realtime.Method.EntityChange(nameof(Notification)), new EntityChangeDto<long> { EntityId = newEntity.Id, Action = EntityChangeAction.Created }, cancellationToken));
            return _mapper.Map<NotificationDto>(newEntity);
        }

        public async Task<NotificationPreferenceDto> GetPreferenceAsync(int userId, NotificationType type, CancellationToken cancellationToken = default)
        {
            var entity = await _notificationPreferenceRepository.FirstOrDefaultAsync(x => x.UserId == userId && x.Type == type, cancellationToken);
            return CreatePreferenceDto(userId, type, entity);
        }

        public NotificationPreferenceDto CreatePreferenceDto(int userId, NotificationType type, NotificationPreference entity)
        {
            var dto = entity == null ? new NotificationPreferenceDto { UserId = userId, Type = type, IsInAppEnabled = true, IsEmailEnabled = true } : _mapper.Map<NotificationPreferenceDto>(entity);
            dto.IsEmailEnabled |= NotificationPreferences.RequiredEmailTypes.Contains(type);
            return dto;
        }
    }
}