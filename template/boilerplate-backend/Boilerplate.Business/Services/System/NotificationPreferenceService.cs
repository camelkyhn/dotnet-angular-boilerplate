using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Storage.Repositories.System;

namespace Boilerplate.Business.Services.System
{
    public interface INotificationPreferenceService
    {
        Task<List<GetNotificationPreferenceForViewDto>> GetListAsync(CancellationToken cancellationToken = default);

        Task<List<GetNotificationPreferenceForViewDto>> CreateOrUpdateAsync(List<CreateOrUpdateNotificationPreferenceDto> dtos, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class NotificationPreferenceService : Service, INotificationPreferenceService
    {
        private readonly INotificationPreferenceRepository _notificationPreferenceRepository;
        private readonly INotificationManager _notificationManager;

        public NotificationPreferenceService(ServiceContext serviceContext, INotificationPreferenceRepository notificationPreferenceRepository, INotificationManager notificationManager) : base(serviceContext)
        {
            _notificationPreferenceRepository = notificationPreferenceRepository;
            _notificationManager = notificationManager;
        }

        private int CurrentUserId => AppSession.UserId.GetValueOrDefault();

        public async Task<List<GetNotificationPreferenceForViewDto>> GetListAsync(CancellationToken cancellationToken = default)
        {
            var userId = CurrentUserId;
            var notificationPreferenceList = await _notificationPreferenceRepository.GetListByUserIdAsync(userId, cancellationToken);
            var entityDictionary = notificationPreferenceList.ToDictionary(x => x.Type);
            return NotificationPreferences.ConfigurableTypes.Select(type => CreateViewDto(userId, type, entityDictionary.GetValueOrDefault(type))).ToList();
        }

        public async Task<List<GetNotificationPreferenceForViewDto>> CreateOrUpdateAsync(List<CreateOrUpdateNotificationPreferenceDto> dtos, CancellationToken cancellationToken = default)
        {
            if (dtos == null || dtos.Any(x => !NotificationPreferences.ConfigurableTypes.Contains(x.Type)) || dtos.Select(x => x.Type).Distinct().Count() != dtos.Count)
            {
                throw new BusinessRuleException(Errors.InvalidRequest);
            }

            var userId = CurrentUserId;
            var notificationPreferenceList = await _notificationPreferenceRepository.GetListByUserIdAsync(userId, cancellationToken);
            var entityDictionary = notificationPreferenceList.ToDictionary(x => x.Type);
            var entities = dtos.Select(dto =>
            {
                var entity = Mapper.Map<NotificationPreference>(dto);
                entity.Id = entityDictionary.GetValueOrDefault(dto.Type)?.Id ?? 0;
                entity.UserId = userId;
                entity.IsEmailEnabled = dto.IsEmailEnabled || NotificationPreferences.RequiredEmailTypes.Contains(dto.Type);
                return entity;
            }).ToList();
            await using (var transaction = await _notificationPreferenceRepository.BeginTransactionAsync(cancellationToken))
            {
                await _notificationPreferenceRepository.BulkCreateAsync(entities.Where(x => x.Id == 0).ToList(), cancellationToken);
                await _notificationPreferenceRepository.BulkUpdateAsync(entities.Where(x => x.Id != 0).ToList(), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            return await GetListAsync(cancellationToken);
        }

        private GetNotificationPreferenceForViewDto CreateViewDto(int userId, NotificationType type, NotificationPreference entity)
        {
            return new GetNotificationPreferenceForViewDto
            {
                NotificationPreference = _notificationManager.CreatePreferenceDto(userId, type, entity),
                IsEmailRequired = NotificationPreferences.RequiredEmailTypes.Contains(type)
            };
        }
    }
}