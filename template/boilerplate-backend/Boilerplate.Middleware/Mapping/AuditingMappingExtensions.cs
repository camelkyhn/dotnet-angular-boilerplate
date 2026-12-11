using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Base.Entity;

namespace Boilerplate.Middleware.Mapping
{
    public static class AuditingMappingExtensions
    {
        public static void ForAuditors<TSource, TDestination>(this TypeMapExpression<TSource, TDestination> map) where TSource : IAuditedEntity where TDestination : BaseViewDto
        {
            map.ForMember(d => d.Creator, s => new EntityAuditorForViewDto
                {
                    Id = s.CreatorUserId,
                    FirstName = s.CreatorUser.FirstName,
                    LastName = s.CreatorUser.LastName,
                    FullName = s.CreatorUserId != null ? s.CreatorUser.FirstName + " " + s.CreatorUser.LastName : null,
                    UserName = s.CreatorUser.UserName,
                    Email = s.CreatorUser.Email,
                    ImageFileRecordId = s.CreatorUser.ImageFileRecordId,
                    AuditedTime = s.CreationTime
                })
                .ForMember(d => d.LastModifier, s => new EntityAuditorForViewDto
                {
                    Id = s.LastModifierUserId ?? s.CreatorUserId,
                    FirstName = s.LastModifierUser != null ? s.LastModifierUser.FirstName : s.CreatorUser.FirstName,
                    LastName = s.LastModifierUser != null ? s.LastModifierUser.LastName : s.CreatorUser.LastName,
                    FullName = s.LastModifierUser != null
                        ? s.LastModifierUser.FirstName + " " + s.LastModifierUser.LastName
                        : s.CreatorUserId != null
                            ? s.CreatorUser.FirstName + " " + s.CreatorUser.LastName
                            : null,
                    UserName = s.LastModifierUser != null ? s.LastModifierUser.UserName : s.CreatorUser.UserName,
                    Email = s.LastModifierUser != null ? s.LastModifierUser.Email : s.CreatorUser.Email,
                    ImageFileRecordId = s.LastModifierUser != null ? s.LastModifierUser.ImageFileRecordId : s.CreatorUser.ImageFileRecordId,
                    AuditedTime = s.LastModificationTime ?? s.CreationTime
                })
                .ForMember(d => d.IsCreatedByCurrentUser, (s, context) => s.CreatorUserId != null && s.CreatorUserId == context.CurrentUserId);
        }
    }
}