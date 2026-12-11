using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Managers.Identity;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.EntityHistoryRecords;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Business.Services.System
{
    public interface IEntityHistoryRecordService
    {
        Task<PaginatedResult<GetEntityHistoryRecordForViewDto>> GetListAsync(EntityHistoryRecordFilterDto filterDto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class EntityHistoryRecordService : Service, IEntityHistoryRecordService
    {
        private readonly IEntityHistoryRecordRepository _entityHistoryRecordRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPermissionManager _permissionManager;

        public EntityHistoryRecordService(ServiceContext serviceContext, IEntityHistoryRecordRepository entityHistoryRecordRepository, IUserRepository userRepository, IPermissionManager permissionManager) : base(serviceContext)
        {
            _entityHistoryRecordRepository = entityHistoryRecordRepository;
            _userRepository = userRepository;
            _permissionManager = permissionManager;
        }

        public async Task<PaginatedResult<GetEntityHistoryRecordForViewDto>> GetListAsync(EntityHistoryRecordFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            var trackableEntity = EntityConfiguration.FindTrackableEntity(filterDto.EntityName);
            if (trackableEntity == null)
            {
                return PaginatedResult.Create(new List<GetEntityHistoryRecordForViewDto>(), filterDto);
            }

            var isGranted = await _permissionManager.IsGrantedAsync(CurrentUser, trackableEntity.GetPermission);
            if (!isGranted)
            {
                throw new BusinessRuleException(Errors.ForbiddenRequest, StatusCodes.Status403Forbidden);
            }

            var entities = await _entityHistoryRecordRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<EntityHistoryRecord, GetEntityHistoryRecordForViewDto>(), cancellationToken);
            var userIdList = entities.Where(x => x.EntityHistoryRecord.UserId != null).Select(x => x.EntityHistoryRecord.UserId.Value).Distinct().ToList();
            var auditorList = await _userRepository.GetAuditorListAsync(userIdList, cancellationToken);
            var userDictionary = auditorList.ToDictionary(x => x.Id.GetValueOrDefault());
            foreach (var entity in entities.Where(x => x.EntityHistoryRecord.UserId != null))
            {
                if (userDictionary.TryGetValue(entity.EntityHistoryRecord.UserId.GetValueOrDefault(), out var user))
                {
                    entity.UserFullName = user.FullName;
                    entity.UserImageFileRecordId = user.ImageFileRecordId;
                }
            }

            return PaginatedResult.Create(entities, filterDto);
        }
    }
}