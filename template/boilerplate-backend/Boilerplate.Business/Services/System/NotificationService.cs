using System;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.System;

namespace Boilerplate.Business.Services.System
{
    public interface INotificationService
    {
        Task<GetNotificationForViewDto> GetAsync(long id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetNotificationForViewDto>> GetListAsync(NotificationFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<int> GetCurrentUserUnreadCountAsync(CancellationToken cancellationToken = default);

        Task MarkCurrentUserNotificationAsReadAsync(long id, CancellationToken cancellationToken = default);

        Task MarkAllCurrentUserNotificationsAsReadAsync(CancellationToken cancellationToken = default);

        Task HardDeleteCurrentUserNotificationAsync(long id, CancellationToken cancellationToken = default);

        Task HardDeleteCurrentUserReadNotificationsAsync(CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class NotificationService : Service, INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
#if ANNOUNCEMENTS
        private readonly IAnnouncementFileRecordRepository _announcementFileRecordRepository;
#endif
        private readonly TimeProvider _timeProvider;

        public NotificationService(ServiceContext serviceContext,
            INotificationRepository notificationRepository,
#if ANNOUNCEMENTS
            IAnnouncementFileRecordRepository announcementFileRecordRepository,
#endif
            TimeProvider timeProvider) : base(serviceContext)
        {
            _notificationRepository = notificationRepository;
#if ANNOUNCEMENTS
            _announcementFileRecordRepository = announcementFileRecordRepository;
#endif
            _timeProvider = timeProvider;
        }

        private int CurrentUserId => AppSession.UserId.GetValueOrDefault();

        private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

        public async Task<GetNotificationForViewDto> GetAsync(long id, CancellationToken cancellationToken = default)
        {
            var entity = await _notificationRepository.GetAsSelectedAsync(id, Mapper.GetProjection<Notification, GetNotificationForViewDto>(), cancellationToken);
            if (entity == null || entity.Notification.UserId != CurrentUserId)
            {
                throw new NotFoundException(nameof(Notification));
            }

#if ANNOUNCEMENTS
            if (entity.Notification.AnnouncementId != null)
            {
                var announcementId = entity.Notification.AnnouncementId.Value;
                entity.AnnouncementContent = await _notificationRepository.GetAsSelectedAsync(id, x => x.Announcement.Content, cancellationToken);
                var announcementFileRecordList = await _announcementFileRecordRepository.GetListByAnnouncementIdAsync(announcementId, cancellationToken);
                entity.AnnouncementFileRecords = announcementFileRecordList.FindAll(x => !x.AnnouncementFileRecord.IsInline);
            }

#endif
            return entity;
        }

        public async Task<PaginatedResult<GetNotificationForViewDto>> GetListAsync(NotificationFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            filterDto.UserId = CurrentUserId;
            var entities = await _notificationRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<Notification, GetNotificationForViewDto>(), cancellationToken);
            return PaginatedResult.Create(entities, filterDto);
        }

        public async Task<int> GetCurrentUserUnreadCountAsync(CancellationToken cancellationToken = default)
        {
            return await _notificationRepository.GetUnreadCountByUserIdAsync(CurrentUserId, cancellationToken);
        }

        public async Task MarkCurrentUserNotificationAsReadAsync(long id, CancellationToken cancellationToken = default)
        {
            var readCount = await _notificationRepository.MarkAsReadAsync(x => x.Id == id && x.UserId == CurrentUserId, Now, cancellationToken);
            if (readCount > 0)
            {
                await RealtimeNotifier.SendToUserAsync(CurrentUserId, Realtime.Method.EntityChange(nameof(Notification)), new EntityChangeDto<long> { EntityId = id, Action = EntityChangeAction.Updated }, cancellationToken);
            }
        }

        public async Task MarkAllCurrentUserNotificationsAsReadAsync(CancellationToken cancellationToken = default)
        {
            var readCount = await _notificationRepository.MarkAsReadAsync(x => x.UserId == CurrentUserId, Now, cancellationToken);
            if (readCount > 0)
            {
                await RealtimeNotifier.SendToUserAsync(CurrentUserId, Realtime.Method.EntityChange(nameof(Notification)), new EntityChangeDto<long> { EntityId = 0L, Action = EntityChangeAction.Updated }, cancellationToken);
            }
        }

        public async Task HardDeleteCurrentUserNotificationAsync(long id, CancellationToken cancellationToken = default)
        {
            var deletedCount = await _notificationRepository.BulkHardDeleteAsync(x => x.Id == id && x.UserId == CurrentUserId, cancellationToken);
            if (deletedCount == 0)
            {
                throw new NotFoundException(nameof(Notification));
            }

            await RealtimeNotifier.SendToUserAsync(CurrentUserId, Realtime.Method.EntityChange(nameof(Notification)), new EntityChangeDto<long> { EntityId = id, Action = EntityChangeAction.Deleted }, cancellationToken);
        }

        public async Task HardDeleteCurrentUserReadNotificationsAsync(CancellationToken cancellationToken = default)
        {
            var deletedCount = await _notificationRepository.BulkHardDeleteAsync(x => x.UserId == CurrentUserId && x.ReadTime != null, cancellationToken);
            if (deletedCount > 0)
            {
                await RealtimeNotifier.SendToUserAsync(CurrentUserId, Realtime.Method.EntityChange(nameof(Notification)), new EntityChangeDto<long> { EntityId = 0L, Action = EntityChangeAction.Deleted }, cancellationToken);
            }
        }
    }
}