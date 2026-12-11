using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.System;
using Boilerplate.Storage.Repositories;

namespace Boilerplate.Business.Services
{
    public abstract class CrudService<TKey, TEntity, TFilterDto, TViewDto, TEntityDto, TCreateOrUpdateDto> : Service
        where TKey : struct, IEquatable<TKey>
        where TEntity : class, IEntity<TKey>
        where TFilterDto : FilterDto
        where TEntityDto : IEntityDto<TKey>
        where TCreateOrUpdateDto : class, IEntityDto<TKey?>
    {
        private static readonly string EntityName = typeof(TEntity).Name;
        private readonly IRepository<TKey, TEntity, TFilterDto> _repository;

        protected CrudService(ServiceContext serviceContext, IRepository<TKey, TEntity, TFilterDto> repository) : base(serviceContext)
        {
            _repository = repository;
        }

        public virtual async Task<TViewDto> GetAsync(TKey id, CancellationToken cancellationToken = default)
        {
            var viewDto = await _repository.GetAsSelectedAsync(id, Mapper.GetProjection<TEntity, TViewDto>(), cancellationToken);
            if (viewDto == null)
            {
                throw new NotFoundException(EntityName);
            }

            return viewDto;
        }

        public virtual async Task<PaginatedResult<TViewDto>> GetListAsync(TFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            var viewDtos = await _repository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<TEntity, TViewDto>(), cancellationToken);
            return PaginatedResult.Create(viewDtos, filterDto);
        }

        public virtual async Task<TEntityDto> CreateOrUpdateAsync(TCreateOrUpdateDto dto, CancellationToken cancellationToken = default)
        {
            await ValidateAsync(dto, cancellationToken);
            var action = dto.Id == null ? EntityChangeAction.Created : EntityChangeAction.Updated;
            var entity = action == EntityChangeAction.Created ? await CreateEntityAsync(dto, cancellationToken) : await UpdateEntityAsync(dto, cancellationToken);
            var entityDto = Mapper.Map<TEntityDto>(entity);
            await NotifyEntityChangeAsync(EntityName, entityDto.Id, action);

            return entityDto;
        }

        public virtual async Task DeleteAsync(TKey id, CancellationToken cancellationToken = default)
        {
            List<Func<Task>> afterCommitActions;
            await using (var transaction = await _repository.BeginTransactionAsync(cancellationToken))
            {
                var isDeleted = await _repository.DeleteAsync(id, cancellationToken);
                if (!isDeleted)
                {
                    throw new NotFoundException(EntityName);
                }

                afterCommitActions = await DeleteRelatedAsync(id, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangeAsync(EntityName, id, EntityChangeAction.Deleted);
            foreach (var afterCommitAction in afterCommitActions)
            {
                await afterCommitAction();
            }
        }

        protected virtual Task ValidateAsync(TCreateOrUpdateDto dto, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        protected virtual async Task<TEntity> CreateEntityAsync(TCreateOrUpdateDto dto, CancellationToken cancellationToken)
        {
            return await _repository.CreateAsync(Mapper.Map<TEntity>(dto), cancellationToken);
        }

        protected virtual async Task<TEntity> UpdateEntityAsync(TCreateOrUpdateDto dto, CancellationToken cancellationToken)
        {
            var entity = await _repository.UpdateAsync(dto, cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(EntityName);
            }

            return entity;
        }

        protected virtual Task<List<Func<Task>>> DeleteRelatedAsync(TKey id, CancellationToken cancellationToken)
        {
            return Task.FromResult(new List<Func<Task>>());
        }
    }
}