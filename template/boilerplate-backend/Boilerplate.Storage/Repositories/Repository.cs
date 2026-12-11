using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.Extensions;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Storage.Extensions;

namespace Boilerplate.Storage.Repositories
{
    public interface IRepository<TKey, TEntity> where TKey : struct, IEquatable<TKey> where TEntity : class, IEntity<TKey>
    {
        IQueryable<TEntity> GetTableAsQueryable();

        Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the <see cref="TEntity"/> entity by id.
        /// </summary>
        /// <param name="id">The primary key of the table.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the <see cref="TEntity"/> by id, or null if it is not found.</returns>
        Task<TEntity> GetAsync(TKey id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the <see cref="TEntity"/> entity by id.
        /// </summary>
        /// <param name="id">The primary key of the table.</param>
        /// <param name="selectExpression">A projection function to apply to each.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the <see cref="TEntity"/> by id, or null if it is not found.</returns>
        Task<TEntity> GetAsSelectedAsync(TKey id, Expression<Func<TEntity, TEntity>> selectExpression, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the <see cref="TEntity"/> entity by id.
        /// </summary>
        /// <param name="id">The primary key of the table.</param>
        /// <param name="selectExpression">A projection function to apply to each.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the <see cref="TEntity"/> by id, or null if it is not found.</returns>
        Task<TResult> GetAsSelectedAsync<TResult>(TKey id, Expression<Func<TEntity, TResult>> selectExpression, CancellationToken cancellationToken = default);

        Task<TEntity> CreateAsync<TEntityDto>(TEntityDto dto, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>;

        Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task<List<TEntity>> BulkCreateAsync<TEntityDto>(List<TEntityDto> dtos, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>;

        Task<List<TEntity>> BulkCreateAsync(List<TEntity> entities, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update the <see cref="TEntity"/> entity with the values of the dto.
        /// </summary>
        /// <returns>Returns the updated <see cref="TEntity"/>, or null if it is not found.</returns>
        Task<TEntity> UpdateAsync<TEntityDto>(TEntityDto dto, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>;

        /// <summary>
        /// Update the <see cref="TEntity"/> entity with the values of the given entity.
        /// </summary>
        /// <returns>Returns the updated <see cref="TEntity"/>, or null if it is not found.</returns>
        Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task<List<TEntity>> BulkUpdateAsync<TEntityDto>(List<TEntityDto> dtos, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>;

        Task<List<TEntity>> BulkUpdateAsync(List<TEntity> updatedEntities, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the ids that do not belong to any <see cref="TEntity"/> entity.
        /// </summary>
        /// <param name="idList">The primary keys to look up.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the ids that are not found.</returns>
        Task<List<TKey>> GetNotExistingIdListAsync(List<TKey> idList, CancellationToken cancellationToken = default);

        /// <summary>
        /// Delete the <see cref="TEntity"/> entity by id.
        /// </summary>
        /// <returns>Returns false if the entity is not found.</returns>
        Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Delete every <see cref="TEntity"/> entity that matches the expression.
        /// </summary>
        /// <param name="expression">A function to test each entity for a condition.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the id list of the deleted entities.</returns>
        Task<List<TKey>> BulkDeleteAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default);

        /// <summary>
        /// Permanently delete every <see cref="TEntity"/> entity that matches the expression with a single command, without loading the entities.
        /// </summary>
        /// <param name="expression">A function to test each entity for a condition.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task.</param>
        /// <returns>Returns the number of the deleted entities.</returns>
        Task<int> BulkHardDeleteAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default);

        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

        Task RunAfterCommitAsync(Func<Task> action);

        Task CreateSavepointAsync(IDbContextTransaction transaction, string pointName, CancellationToken cancellationToken = default);

        Task RollbackToSavepointAsync(IDbContextTransaction transaction, string pointName, CancellationToken cancellationToken = default);

        Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class Repository<TKey, TEntity> : IRepository<TKey, TEntity> where TKey : struct, IEquatable<TKey> where TEntity : class, IEntity<TKey>, new()
    {
        protected DatabaseContext Context { get; }
        protected IMapper Mapper { get; }
        protected DbSet<TEntity> Table { get; }

        protected static readonly bool IsCreationAuditedEntity = typeof(ICreationAuditedEntity).IsAssignableFrom(typeof(TEntity));
        protected static readonly bool IsModificationAuditedEntity = typeof(IModificationAuditedEntity).IsAssignableFrom(typeof(TEntity));
        protected static readonly bool IsDeletionAuditedEntity = typeof(IDeletionAuditedEntity).IsAssignableFrom(typeof(TEntity));

        public Repository(DatabaseContext context, IMapper mapper)
        {
            Context = context;
            Mapper = mapper;
            Table = context.Set<TEntity>();
        }

        public IQueryable<TEntity> GetTableAsQueryable()
        {
            if (IsDeletionAuditedEntity)
            {
                return Table.Where(x => !((IDeletionAuditedEntity)x).IsDeleted);
            }

            return Table.AsQueryable();
        }

        public virtual async Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().FirstOrDefaultAsync(expression, cancellationToken);
        }

        public virtual async Task<TEntity> GetAsync(TKey id, CancellationToken cancellationToken = default)
        {
            return await FindAsync(id, cancellationToken);
        }

        public virtual async Task<TEntity> GetAsSelectedAsync(TKey id, Expression<Func<TEntity, TEntity>> selectExpression, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().Where(e => e.Id.Equals(id)).Select(selectExpression).FirstOrDefaultAsync(cancellationToken);
        }

        public virtual async Task<TResult> GetAsSelectedAsync<TResult>(TKey id, Expression<Func<TEntity, TResult>> selectExpression, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().Where(e => e.Id.Equals(id)).Select(selectExpression).FirstOrDefaultAsync(cancellationToken);
        }

        public virtual async Task<TEntity> CreateAsync<TEntityDto>(TEntityDto dto, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>
        {
            var entity = Mapper.Map<TEntity>(dto);
            await Context.AddAsync(entity, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
            return entity;
        }

        public virtual async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            await Context.AddAsync(entity, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
            return entity;
        }

        public virtual async Task<List<TEntity>> BulkCreateAsync<TEntityDto>(List<TEntityDto> dtos, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>
        {
            var entities = dtos.Select(Mapper.Map<TEntity>).ToList();
            return await BulkCreateAsync(entities, cancellationToken);
        }

        public virtual async Task<List<TEntity>> BulkCreateAsync(List<TEntity> entities, CancellationToken cancellationToken = default)
        {
            var list = entities.ToList();
            if (list.Count == 0)
            {
                return list;
            }

            await Context.AddRangeAsync(list, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
            return list;
        }

        public virtual async Task<TEntity> UpdateAsync<TEntityDto>(TEntityDto dto, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>
        {
            var oldEntity = await FindAsync(dto.Id.GetValueOrDefault(), cancellationToken);
            if (oldEntity == null)
            {
                return null;
            }

            AttachIfNot(oldEntity);
            Mapper.Map(dto, oldEntity);
            await Context.SaveChangesAsync(cancellationToken);
            return oldEntity;
        }

        public virtual async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            var oldEntity = await FindAsync(entity.Id, cancellationToken);
            if (oldEntity == null)
            {
                return null;
            }

            AttachIfNot(oldEntity);
            CopyValues(entity, oldEntity);
            await Context.SaveChangesAsync(cancellationToken);
            return oldEntity;
        }

        public virtual async Task<List<TEntity>> BulkUpdateAsync<TEntityDto>(List<TEntityDto> dtos, CancellationToken cancellationToken = default) where TEntityDto : class, IEntityDto<TKey?>
        {
            var dtoList = dtos.ToList();
            if (dtoList.Count == 0)
            {
                return new List<TEntity>();
            }

            var idList = dtoList.Select(dto => dto.Id.GetValueOrDefault()).Distinct().ToList();
            var existingEntityIdDictionary = await GetExistingForUpdateAsync(idList, cancellationToken);

            var result = new List<TEntity>(dtoList.Count);
            foreach (var dto in dtoList)
            {
                if (!existingEntityIdDictionary.TryGetValue(dto.Id.GetValueOrDefault(), out var oldEntity))
                {
                    continue;
                }

                AttachIfNot(oldEntity);
                Mapper.Map(dto, oldEntity);
                result.Add(oldEntity);
            }

            await Context.SaveChangesAsync(cancellationToken);
            return result;
        }

        public virtual async Task<List<TEntity>> BulkUpdateAsync(List<TEntity> updatedEntities, CancellationToken cancellationToken = default)
        {
            var updatedList = updatedEntities.ToList();
            if (updatedList.Count == 0)
            {
                return new List<TEntity>();
            }

            var idList = updatedList.Select(e => e.Id).Distinct().ToList();
            var existingEntityIdDictionary = await GetExistingForUpdateAsync(idList, cancellationToken);

            var result = new List<TEntity>(updatedList.Count);
            foreach (var updated in updatedList)
            {
                if (!existingEntityIdDictionary.TryGetValue(updated.Id, out var oldEntity))
                {
                    continue;
                }

                AttachIfNot(oldEntity);
                CopyValues(updated, oldEntity);
                result.Add(oldEntity);
            }

            await Context.SaveChangesAsync(cancellationToken);
            return result;
        }

        private async Task<Dictionary<TKey, TEntity>> GetExistingForUpdateAsync(List<TKey> idList, CancellationToken cancellationToken = default)
        {
            var existingEntities = await GetTableAsQueryable().Where(e => idList.Contains(e.Id)).ToListAsync(cancellationToken);
            return existingEntities.ToDictionary(e => e.Id);
        }

        public virtual async Task<List<TKey>> GetNotExistingIdListAsync(List<TKey> idList, CancellationToken cancellationToken = default)
        {
            var existingIdList = await GetTableAsQueryable().Where(e => idList.Contains(e.Id)).Select(e => e.Id).ToListAsync(cancellationToken);
            return idList.Except(existingIdList).ToList();
        }

        public virtual async Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default)
        {
            var oldEntity = await FindAsync(id, cancellationToken);
            if (oldEntity == null)
            {
                return false;
            }

            AttachIfNot(oldEntity);
            if (oldEntity is IDeletionAuditedEntity deletedEntity)
            {
                deletedEntity.IsDeleted = true;
            }
            else
            {
                Context.Remove(oldEntity);
            }

            await Context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public virtual async Task<List<TKey>> BulkDeleteAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default)
        {
            var oldEntities = await GetTableAsQueryable().Where(expression).ToListAsync(cancellationToken);
            if (oldEntities.Count == 0)
            {
                return [];
            }

            if (IsDeletionAuditedEntity)
            {
                foreach (var oldEntity in oldEntities)
                {
                    ((IDeletionAuditedEntity)oldEntity).IsDeleted = true;
                }
            }
            else
            {
                Context.RemoveRange(oldEntities);
            }

            await Context.SaveChangesAsync(cancellationToken);
            return oldEntities.Select(x => x.Id).ToList();
        }

        public virtual async Task<int> BulkHardDeleteAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default)
        {
            return await Table.Where(expression).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return await Context.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task RunAfterCommitAsync(Func<Task> action)
        {
            await Context.RunAfterCommitAsync(action);
        }

        public async Task CreateSavepointAsync(IDbContextTransaction transaction, string pointName, CancellationToken cancellationToken = default)
        {
            await transaction.CreateSavepointAsync(pointName, cancellationToken);
        }

        public async Task RollbackToSavepointAsync(IDbContextTransaction transaction, string pointName, CancellationToken cancellationToken = default)
        {
            await transaction.RollbackToSavepointAsync(pointName, cancellationToken);
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            await Context.Database.CommitTransactionAsync(cancellationToken);
        }

        private async Task<TEntity> FindAsync(TKey id, CancellationToken cancellationToken = default)
        {
            return await GetTableAsQueryable().FirstOrDefaultAsync(e => e.Id.Equals(id), cancellationToken);
        }

        private void CopyValues(TEntity source, TEntity destination)
        {
            if (ReferenceEquals(source, destination))
            {
                return;
            }

            var sourceEntry = Context.Entry(source);
            foreach (var property in Context.Entry(destination).Properties.Where(x => !x.Metadata.IsPrimaryKey() && x.Metadata.GetAfterSaveBehavior() == PropertySaveBehavior.Save))
            {
                property.CurrentValue = sourceEntry.Property(property.Metadata.Name).CurrentValue;
            }
        }

        private void AttachIfNot(TEntity entity)
        {
            if (!Table.Local.Contains(entity))
            {
                Table.Attach(entity);
            }
        }
    }

    public interface IRepository<TKey, TEntity, in TFilterDto> : IRepository<TKey, TEntity>
        where TKey : struct, IEquatable<TKey>
        where TEntity : class, IEntity<TKey>
        where TFilterDto : FilterDto
    {
        Task<List<TEntity>> GetListAsync(TFilterDto filter, CancellationToken cancellationToken = default);

        Task<List<TEntity>> GetListAsSelectedAsync(TFilterDto filter, Expression<Func<TEntity, TEntity>> selectExpression, CancellationToken cancellationToken = default);

        Task<List<TResult>> GetListAsSelectedAsync<TResult>(TFilterDto filter, Expression<Func<TEntity, TResult>> selectExpression, CancellationToken cancellationToken = default);

        IQueryable<TEntity> Filter(IQueryable<TEntity> queryableSet, TFilterDto filter);
    }

    [ScopedDependency]
    public class Repository<TKey, TEntity, TFilterDto> : Repository<TKey, TEntity>, IRepository<TKey, TEntity, TFilterDto>
        where TKey : struct, IEquatable<TKey>
        where TEntity : class, IEntity<TKey>, new()
        where TFilterDto : FilterDto
    {
        public Repository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public virtual async Task<List<TEntity>> GetListAsync(TFilterDto filter, CancellationToken cancellationToken = default)
        {
            var filteredQueryableSet = Filter(Table, filter);
            filter.TotalCount = await filteredQueryableSet.CountAsync(cancellationToken);
            return await ApplyPagination(filteredQueryableSet, filter).AsNoTracking().ToListAsync(cancellationToken);
        }

        public virtual async Task<List<TEntity>> GetListAsSelectedAsync(TFilterDto filter, Expression<Func<TEntity, TEntity>> selectExpression, CancellationToken cancellationToken = default)
        {
            var filteredQueryableSet = Filter(Table, filter);
            filter.TotalCount = await filteredQueryableSet.CountAsync(cancellationToken);
            return await ApplyPagination(filteredQueryableSet, filter).AsNoTracking().Select(selectExpression).ToListAsync(cancellationToken);
        }

        public virtual async Task<List<TResult>> GetListAsSelectedAsync<TResult>(TFilterDto filter, Expression<Func<TEntity, TResult>> selectExpression, CancellationToken cancellationToken = default)
        {
            var filteredQueryableSet = Filter(Table, filter);
            filter.TotalCount = await filteredQueryableSet.CountAsync(cancellationToken);
            return await ApplyPagination(filteredQueryableSet, filter).AsNoTracking().Select(selectExpression).ToListAsync(cancellationToken);
        }

        public virtual IQueryable<TEntity> Filter(IQueryable<TEntity> queryableSet, TFilterDto filter)
        {
            if (IsCreationAuditedEntity)
            {
                if (filter.CreatedBeforeDate != null && filter.CreatedBeforeDate != DateTime.MinValue)
                {
                    queryableSet = queryableSet.Where(entity => ((ICreationAuditedEntity)entity).CreationTime.Date < filter.CreatedBeforeDate.Value.Date);
                }

                if (filter.CreatedAfterDate != null && filter.CreatedAfterDate != DateTime.MinValue)
                {
                    queryableSet = queryableSet.Where(entity => ((ICreationAuditedEntity)entity).CreationTime.Date > filter.CreatedAfterDate.Value.Date);
                }

                if (!string.IsNullOrEmpty(filter.CreatorUserEmail))
                {
                    queryableSet = queryableSet.Where(entity => EF.Functions.ILike(((ICreationAuditedEntity)entity).CreatorUser.Email, filter.CreatorUserEmail.ToContainsLikePattern(), LikePatterns.EscapeCharacter));
                }
            }

            if (IsModificationAuditedEntity)
            {
                if (filter.ModifiedBeforeDate != null && filter.ModifiedBeforeDate != DateTime.MinValue)
                {
                    queryableSet = queryableSet.Where(entity => ((IModificationAuditedEntity)entity).LastModificationTime.Value.Date < filter.ModifiedBeforeDate.Value.Date);
                }

                if (filter.ModifiedAfterDate != null && filter.ModifiedAfterDate != DateTime.MinValue)
                {
                    queryableSet = queryableSet.Where(entity => ((IModificationAuditedEntity)entity).LastModificationTime.Value.Date > filter.ModifiedAfterDate.Value.Date);
                }

                if (!string.IsNullOrEmpty(filter.ModifierUserEmail))
                {
                    queryableSet = queryableSet.Where(entity => EF.Functions.ILike(((IModificationAuditedEntity)entity).LastModifierUser.Email, filter.ModifierUserEmail.ToContainsLikePattern(), LikePatterns.EscapeCharacter));
                }
            }

            if (IsDeletionAuditedEntity)
            {
                if (filter.IsDeleted != null)
                {
                    queryableSet = queryableSet.Where(entity => ((IDeletionAuditedEntity)entity).IsDeleted == filter.IsDeleted);
                }
                else
                {
                    queryableSet = queryableSet.Where(entity => !((IDeletionAuditedEntity)entity).IsDeleted);
                }
            }

            if (string.IsNullOrEmpty(filter.SortBy))
            {
                return queryableSet.OrderByDescending(x => x.Id);
            }

            var (sortProperty, descending) = ParseSortBy(filter.SortBy);
            IOrderedQueryable<TEntity> orderedSet;
            if (IsCreationAuditedEntity && IsModificationAuditedEntity && sortProperty == nameof(IModificationAuditedEntity.LastModificationTime))
            {
                Expression<Func<TEntity, DateTime>> lastChangeTime = entity => ((IModificationAuditedEntity)entity).LastModificationTime ?? ((ICreationAuditedEntity)entity).CreationTime;
                orderedSet = descending ? queryableSet.OrderByDescending(lastChangeTime) : queryableSet.OrderBy(lastChangeTime);
            }
            else
            {
                orderedSet = (IOrderedQueryable<TEntity>)(descending ? queryableSet.OrderByDescending(sortProperty) : queryableSet.OrderBy(sortProperty));
            }

            return descending ? orderedSet.ThenByDescending(x => x.Id) : orderedSet.ThenBy(x => x.Id);
        }

        protected virtual IReadOnlyCollection<string> SortableProperties => [];

        private (string Property, bool IsDescending) ParseSortBy(string sortBy)
        {
            var parts = sortBy.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var isDescending = parts.Length == 2 && parts[1].Equals(SortDirections.Descending, StringComparison.OrdinalIgnoreCase);
            var isValidDirection = parts.Length == 1 || isDescending || (parts.Length == 2 && parts[1].Equals(SortDirections.Ascending, StringComparison.OrdinalIgnoreCase));
            var property = isValidDirection ? GetAllSortableProperties().FirstOrDefault(x => x.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) : null;
            if (property == null)
            {
                throw new ModelValidationException(nameof(FilterDto.SortBy), Errors.InvalidSortBy);
            }

            return (property, isDescending);
        }

        private IEnumerable<string> GetAllSortableProperties()
        {
            yield return nameof(IEntity<>.Id);
            if (IsCreationAuditedEntity)
            {
                yield return nameof(ICreationAuditedEntity.CreationTime);
                yield return $"{nameof(ICreationAuditedEntity.CreatorUser)}.{nameof(User.FullName)}";
            }

            if (IsModificationAuditedEntity)
            {
                yield return nameof(IModificationAuditedEntity.LastModificationTime);
                yield return $"{nameof(IModificationAuditedEntity.LastModifierUser)}.{nameof(User.FullName)}";
            }

            foreach (var property in SortableProperties)
            {
                yield return property;
            }
        }

        protected static IQueryable<TEntity> ApplyPagination(IQueryable<TEntity> queryableSet, TFilterDto filter)
        {
            var skippedCount = (long)(filter.PageNumber - 1) * filter.PageSize;
            return skippedCount > int.MaxValue ? queryableSet.Take(0) : queryableSet.Skip((int)skippedCount).Take(filter.PageSize);
        }
    }
}