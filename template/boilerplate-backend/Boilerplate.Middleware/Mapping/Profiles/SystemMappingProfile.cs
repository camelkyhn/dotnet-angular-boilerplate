#if ANNOUNCEMENTS
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Dtos.System.Announcements;
#endif
using Boilerplate.Middleware.Dtos.System.ApplicationVariables;
using Boilerplate.Middleware.Dtos.System.EntityHistoryRecords;
using Boilerplate.Middleware.Dtos.System.FileRecords;
using Boilerplate.Middleware.Dtos.System.NotificationPreferences;
using Boilerplate.Middleware.Dtos.System.Notifications;
using Boilerplate.Middleware.Entities.System;
#if ANNOUNCEMENTS
using Boilerplate.Middleware.Enums.System;
#endif

namespace Boilerplate.Middleware.Mapping.Profiles
{
    public sealed class SystemMappingProfile : MappingProfile
    {
        public SystemMappingProfile()
        {
            CreateMap<EntityHistoryRecord, EntityHistoryRecordDto>();
            CreateMap<EntityHistoryRecord, GetEntityHistoryRecordForViewDto>()
                .ForMember(d => d.EntityHistoryRecord, s => s)
                .Ignore(d => d.UserFullName)
                .Ignore(d => d.UserImageFileRecordId);
            CreateMap<FileRecord, FileContentDto>()
                .Ignore(d => d.Content);

#if ANNOUNCEMENTS
            CreateMap<AnnouncementFileRecord, AnnouncementFileRecordDto>();
            CreateMap<CreateOrUpdateAnnouncementFileRecordDto, AnnouncementFileRecord>(MemberValidation.Source);
            CreateMap<AnnouncementFileRecord, GetAnnouncementFileRecordForViewDto>()
                .ForMember(d => d.AnnouncementFileRecord, s => s)
                .ForMember(d => d.AnnouncementTitle, s => s.Announcement != null ? s.Announcement.Title : null)
                .ForMember(d => d.FileRecordName, s => s.FileRecord.Name)
                .ForMember(d => d.FileRecordContentType, s => s.FileRecord.ContentType)
                .ForMember(d => d.FileRecordContentLength, s => s.FileRecord.ContentLength)
                .ForMember(d => d.Creator, s => new EntityAuditorForViewDto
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
                .ForMember(d => d.IsCreatedByCurrentUser, (s, context) => s.CreatorUserId != null && s.CreatorUserId == context.CurrentUserId)
                .Ignore(d => d.LastModifier);

            CreateMap<Announcement, AnnouncementDto>();
            CreateMap<CreateOrUpdateAnnouncementDto, Announcement>(MemberValidation.Source)
                .IgnoreSource(s => s.AttachmentFileRecordIdList);
            CreateMap<Announcement, GetAnnouncementForViewDto>()
                .ForMember(d => d.Announcement, s => s)
                .ForMember(d => d.Sender, s => new EntityAuditorForViewDto
                {
                    Id = s.SenderUserId,
                    FirstName = s.SenderUser.FirstName,
                    LastName = s.SenderUser.LastName,
                    FullName = s.SenderUserId != null ? s.SenderUser.FirstName + " " + s.SenderUser.LastName : null,
                    UserName = s.SenderUser.UserName,
                    Email = s.SenderUser.Email,
                    ImageFileRecordId = s.SenderUser.ImageFileRecordId,
                    AuditedTime = s.SentTime ?? s.ScheduledTime
                })
                .Ignore(d => d.AnnouncementReadCount)
                .Ignore(d => d.RoleNameList)
                .Ignore(d => d.UserList)
                .Ignore(d => d.AnnouncementFileRecords)
                .ForAuditors();

#endif
            CreateMap<Notification, NotificationDto>();
            CreateMap<CreateOrUpdateNotificationDto, Notification>(MemberValidation.Source);
            CreateMap<Notification, GetNotificationForViewDto>()
                .ForMember(d => d.Notification, s => s)
#if ANNOUNCEMENTS
                .ForMember(d => d.AnnouncementTitle, s => s.Announcement != null ? s.Announcement.Title : null)
                .ForMember(d => d.AnnouncementSummary, s => s.Announcement != null ? s.Announcement.Summary : null)
                .ForMember(d => d.AnnouncementSeverity, s => s.Announcement != null ? s.Announcement.Severity : (AnnouncementSeverity?)null)
                .ForMember(d => d.AnnouncementLinkUrl, s => s.Announcement != null ? s.Announcement.LinkUrl : null)
                .ForMember(d => d.AnnouncementLinkText, s => s.Announcement != null ? s.Announcement.LinkText : null)
                .Ignore(d => d.AnnouncementContent)
                .Ignore(d => d.AnnouncementFileRecords)
#endif
                .ForMember(d => d.UserFullName, s => s.User.FirstName + " " + s.User.LastName);

            CreateMap<ApplicationVariable, ApplicationVariableDto>();
            CreateMap<ApplicationVariable, GetApplicationVariableForViewDto>()
                .ForMember(d => d.ApplicationVariable, s => s)
                .ForAuditors();

            CreateMap<NotificationPreference, NotificationPreferenceDto>();
            CreateMap<CreateOrUpdateNotificationPreferenceDto, NotificationPreference>(MemberValidation.Source);
            CreateMap<NotificationPreference, GetNotificationPreferenceForViewDto>()
                .ForMember(d => d.NotificationPreference, s => s)
                .Ignore(d => d.IsEmailRequired);
        }
    }
}