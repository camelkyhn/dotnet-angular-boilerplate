using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Helpers.System;
using Boilerplate.Business.Managers.System;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Dtos.System.Announcements;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Middleware.System;
using Boilerplate.Middleware.System.Options;
using Boilerplate.Storage.Repositories;
using Boilerplate.Storage.Repositories.Identity;
using Boilerplate.Storage.Repositories.System;
using Boilerplate.Storage.Stores;
using Microsoft.Extensions.Options;

namespace Boilerplate.Business.Services.System
{
    public interface IAnnouncementService
    {
        Task<GetAnnouncementForViewDto> GetAsync(long id, CancellationToken cancellationToken = default);

        Task<PaginatedResult<GetAnnouncementForViewDto>> GetListAsync(AnnouncementFilterDto filterDto, CancellationToken cancellationToken = default);

        Task<AnnouncementDto> CreateOrUpdateAsync(CreateOrUpdateAnnouncementDto dto, CancellationToken cancellationToken = default);

        Task<GetAnnouncementForViewDto> SendAsync(long id, CancellationToken cancellationToken = default);

        Task<GetAnnouncementForViewDto> CancelAsync(long id, CancellationToken cancellationToken = default);

        Task SendTestAsync(long id, CancellationToken cancellationToken = default);

        Task DeleteAsync(long id, CancellationToken cancellationToken = default);

        Task<AnnouncementFileRecordDto> UploadFileRecordAsync(UploadAnnouncementFileRecordDto dto, CancellationToken cancellationToken = default);

        Task<int> GetRecipientCountAsync(AnnouncementAudienceDto dto, CancellationToken cancellationToken = default);
    }

    [ScopedDependency]
    public class AnnouncementService : Service, IAnnouncementService
    {
        private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

        private readonly IAnnouncementRepository _announcementRepository;
        private readonly IRepository<Guid, FileRecord> _fileRecordRepository;
        private readonly IAnnouncementFileRecordRepository _announcementFileRecordRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IUserRepository _userRepository;
        private readonly IOutboxMailManager _outboxMailManager;
        private readonly IAnnouncementContentSanitizer _contentSanitizer;
        private readonly IImageProcessingHelper _imageProcessingHelper;
        private readonly IFileStore _fileStore;
        private readonly ClientOptions _clientOptions;
        private readonly TimeProvider _timeProvider;

        public AnnouncementService(ServiceContext serviceContext,
            IAnnouncementRepository announcementRepository,
            IRepository<Guid, FileRecord> fileRecordRepository,
            IAnnouncementFileRecordRepository announcementFileRecordRepository,
            INotificationRepository notificationRepository,
            IRoleRepository roleRepository,
            IUserRepository userRepository,
            IOutboxMailManager outboxMailManager,
            IAnnouncementContentSanitizer contentSanitizer,
            IImageProcessingHelper imageProcessingHelper,
            IFileStore fileStore,
            IOptions<ClientOptions> clientOptions,
            TimeProvider timeProvider) : base(serviceContext)
        {
            _announcementRepository = announcementRepository;
            _fileRecordRepository = fileRecordRepository;
            _announcementFileRecordRepository = announcementFileRecordRepository;
            _notificationRepository = notificationRepository;
            _roleRepository = roleRepository;
            _userRepository = userRepository;
            _outboxMailManager = outboxMailManager;
            _contentSanitizer = contentSanitizer;
            _imageProcessingHelper = imageProcessingHelper;
            _fileStore = fileStore;
            _clientOptions = clientOptions.Value;
            _timeProvider = timeProvider;
        }

        private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

        public async Task<GetAnnouncementForViewDto> GetAsync(long id, CancellationToken cancellationToken = default)
        {
            var entity = await _announcementRepository.GetAsSelectedAsync(id, Mapper.GetProjection<Announcement, GetAnnouncementForViewDto>(), cancellationToken);
            if (entity == null)
            {
                throw new NotFoundException(nameof(Announcement));
            }

            entity.AnnouncementFileRecords = await _announcementFileRecordRepository.GetListByAnnouncementIdAsync(id, cancellationToken);
            entity.RoleNameList = await _roleRepository.GetNameListAsync(entity.Announcement.RoleIdList, cancellationToken);
            entity.UserList = await _userRepository.GetAuditorListAsync(entity.Announcement.UserIdList, cancellationToken);
            await FillReadCountsAsync([entity], cancellationToken);
            return entity;
        }

        public async Task<PaginatedResult<GetAnnouncementForViewDto>> GetListAsync(AnnouncementFilterDto filterDto, CancellationToken cancellationToken = default)
        {
            var announcements = await _announcementRepository.GetListAsSelectedAsync(filterDto, Mapper.GetProjection<Announcement, GetAnnouncementForViewDto>(), cancellationToken);
            await FillReadCountsAsync(announcements, cancellationToken);
            return PaginatedResult.Create(announcements, filterDto);
        }

        public async Task<AnnouncementDto> CreateOrUpdateAsync(CreateOrUpdateAnnouncementDto dto, CancellationToken cancellationToken = default)
        {
            Normalize(dto);
            var content = _contentSanitizer.Sanitize(dto.Content);
            await ValidateAsync(dto, content, cancellationToken);
            var action = dto.Id == null ? EntityChangeAction.Created : EntityChangeAction.Updated;
            Announcement announcement;
            await using (var transaction = await _announcementRepository.BeginTransactionAsync(cancellationToken))
            {
                announcement = action == EntityChangeAction.Created ? new Announcement { Status = AnnouncementStatus.Draft } : await GetChangeableAsync(dto.Id.Value, cancellationToken);
                Mapper.Map(dto, announcement);
                announcement.Content = content.Html;
                announcement.Summary = content.Summary;
                if (announcement.Status == AnnouncementStatus.Scheduled && (announcement.ScheduledTime == null || announcement.ScheduledTime < Now))
                {
                    announcement.ScheduledTime = Now;
                }

                announcement = action == EntityChangeAction.Created ? await _announcementRepository.CreateAsync(announcement, cancellationToken) : await _announcementRepository.UpdateAsync(announcement, cancellationToken);
                var missingIdList = await _announcementFileRecordRepository.LinkAsync(announcement.Id, content.InlineFileRecordIdList, dto.AttachmentFileRecordIdList, Now, AppSession.UserId, cancellationToken);
                if (missingIdList.Count > 0)
                {
                    throw new ModelValidationException(nameof(CreateOrUpdateAnnouncementDto.AttachmentFileRecordIdList), Errors.AnnouncementFileNotFound);
                }

                if (announcement.Status == AnnouncementStatus.Scheduled)
                {
                    var announcementFileRecordList = await _announcementFileRecordRepository.GetListByAnnouncementIdAsync(announcement.Id, cancellationToken);
                    (announcement.EmailSubject, announcement.EmailBody) = ComposeMail(announcement, announcementFileRecordList);
                    announcement = await _announcementRepository.UpdateAsync(announcement, cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangeAsync(nameof(Announcement), announcement.Id, action);
            return Mapper.Map<AnnouncementDto>(announcement);
        }

        public async Task<GetAnnouncementForViewDto> SendAsync(long id, CancellationToken cancellationToken = default)
        {
            var announcement = await _announcementRepository.GetAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Announcement));
            if (announcement.Status != AnnouncementStatus.Draft)
            {
                throw new BusinessRuleException(Errors.AnnouncementCannotBeSent);
            }

            var now = Now;
            announcement.ScheduledTime = announcement.ScheduledTime == null || announcement.ScheduledTime < now ? now : announcement.ScheduledTime;
            if (announcement.ExpirationTime != null && announcement.ExpirationTime <= announcement.ScheduledTime)
            {
                throw new ModelValidationException(nameof(Announcement.ExpirationTime), Errors.AnnouncementExpirationTooEarly);
            }

            announcement.Status = AnnouncementStatus.Scheduled;
            announcement.SenderUserId = AppSession.UserId;
            var announcementFileRecordList = await _announcementFileRecordRepository.GetListByAnnouncementIdAsync(id, cancellationToken);
            (announcement.EmailSubject, announcement.EmailBody) = ComposeMail(announcement, announcementFileRecordList);
            await _announcementRepository.UpdateAsync(announcement, cancellationToken);
            await NotifyEntityChangeAsync(nameof(Announcement), id, EntityChangeAction.Updated);
            return await GetAsync(id, cancellationToken);
        }

        public async Task<GetAnnouncementForViewDto> CancelAsync(long id, CancellationToken cancellationToken = default)
        {
            var isCanceled = await _announcementRepository.CancelAsync(id, cancellationToken);
            if (!isCanceled)
            {
                throw new BusinessRuleException(Errors.AnnouncementCannotBeCancelled);
            }

            await NotifyEntityChangeAsync(nameof(Announcement), id, EntityChangeAction.Updated);
            return await GetAsync(id, cancellationToken);
        }

        public async Task SendTestAsync(long id, CancellationToken cancellationToken = default)
        {
            var announcement = await _announcementRepository.GetAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Announcement));
            if (announcement.Status is not (AnnouncementStatus.Draft or AnnouncementStatus.Scheduled))
            {
                throw new BusinessRuleException(Errors.AnnouncementCannotBeChanged);
            }

            var userId = AppSession.UserId.GetValueOrDefault();
            Notification notification = null;
            await using (var transaction = await _announcementRepository.BeginTransactionAsync(cancellationToken))
            {
                await _notificationRepository.BulkHardDeleteAsync(x => x.UserId == userId && x.AnnouncementId == id, cancellationToken);
                if (announcement.IsInAppEnabled)
                {
                    notification = await _notificationRepository.CreateAsync(new Notification
                    {
                        UserId = userId,
                        Type = NotificationType.Announcement,
                        AnnouncementId = id,
                        CreationTime = Now
                    }, cancellationToken);
                }

                if (announcement.IsEmailEnabled && !string.IsNullOrWhiteSpace(AppSession.UserEmail))
                {
                    var announcementFileRecordList = await _announcementFileRecordRepository.GetListByAnnouncementIdAsync(id, cancellationToken);
                    var (subject, body) = ComposeMail(announcement, announcementFileRecordList);
                    await _outboxMailManager.QueueAsync(new MailDto
                    {
                        ToEmailAddressList = [AppSession.UserEmail],
                        Subject = subject,
                        Message = body,
                        IsBodyPlainText = false
                    }, cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            await RealtimeNotifier.SendToUserAsync(userId, Realtime.Method.EntityChange(nameof(Notification)),
                new EntityChangeDto<long> { EntityId = notification?.Id ?? 0L, Action = notification == null ? EntityChangeAction.Deleted : EntityChangeAction.Created }, CancellationToken.None);
        }

        public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
        {
            var announcement = await _announcementRepository.GetAsSelectedAsync(id, x => new Announcement { Status = x.Status, RecipientCount = x.RecipientCount }, cancellationToken) ?? throw new NotFoundException(nameof(Announcement));
            if (announcement.Status == AnnouncementStatus.Sending)
            {
                throw new BusinessRuleException(Errors.AnnouncementCannotBeChanged);
            }

            await using (var transaction = await _announcementRepository.BeginTransactionAsync(cancellationToken))
            {
                await _announcementFileRecordRepository.BulkHardDeleteWithFileRecordsAsync(x => x.AnnouncementId == id, Now, AppSession.UserId, cancellationToken);
                var isDeleted = await _announcementRepository.DeleteAsync(id, cancellationToken);
                if (!isDeleted)
                {
                    throw new NotFoundException(nameof(Announcement));
                }

                await transaction.CommitAsync(cancellationToken);
            }

            await NotifyEntityChangeAsync(nameof(Announcement), id, EntityChangeAction.Deleted);
            var change = new EntityChangeDto<long> { EntityId = 0L, Action = EntityChangeAction.Deleted };
            if (announcement.RecipientCount > 0)
            {
                await RealtimeNotifier.SendAsync(Realtime.Method.EntityChange(nameof(Notification)), change, CancellationToken.None);
            }
            else
            {
                await RealtimeNotifier.SendToUserAsync(AppSession.UserId.GetValueOrDefault(), Realtime.Method.EntityChange(nameof(Notification)), change, CancellationToken.None);
            }
        }

        public async Task<AnnouncementFileRecordDto> UploadFileRecordAsync(UploadAnnouncementFileRecordDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.File.Length > FileRecords.MaximumAnnouncementFileLength)
            {
                throw new ModelValidationException(nameof(UploadAnnouncementFileRecordDto.File), Errors.AnnouncementFileTooLarge);
            }

            byte[] bytes;
            await using (var stream = dto.File.OpenReadStream())
            {
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream, cancellationToken);
                bytes = memoryStream.ToArray();
            }

            FileRecord fileRecord;
            byte[] content;
            if (!dto.IsInline && bytes.AsSpan().StartsWith(PdfSignature))
            {
                fileRecord = CreateFileRecord(dto.File.FileName, FileRecords.PdfContentType, FileRecords.PdfExtension);
                content = bytes;
            }
            else
            {
                using var imageStream = new MemoryStream(bytes);
                var image = _imageProcessingHelper.CreateContentImage(imageStream);
                if (!image.IsSucceeded)
                {
                    throw new ModelValidationException(nameof(UploadAnnouncementFileRecordDto.File), Errors.InvalidAnnouncementFile);
                }

                fileRecord = CreateFileRecord(dto.File.FileName, ImageProcessingHelper.OutputContentType, ImageProcessingHelper.OutputExtension);
                content = image.Content;
            }

            fileRecord.ContentLength = content.Length;
            await _fileStore.WriteAsync(fileRecord.Id, content, cancellationToken);
            AnnouncementFileRecord announcementFileRecord;
            try
            {
                await using var transaction = await _announcementFileRecordRepository.BeginTransactionAsync(cancellationToken);
                await _fileRecordRepository.CreateAsync(fileRecord, cancellationToken);
                announcementFileRecord = await _announcementFileRecordRepository.CreateAsync(new AnnouncementFileRecord
                {
                    FileRecordId = fileRecord.Id,
                    IsInline = dto.IsInline
                }, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                _fileStore.Delete(fileRecord.Id);
                throw;
            }

            return Mapper.Map<AnnouncementFileRecordDto>(announcementFileRecord);
        }

        public async Task<int> GetRecipientCountAsync(AnnouncementAudienceDto dto, CancellationToken cancellationToken = default)
        {
            return await _announcementRepository.CountRecipientsAsync(dto.AudienceType, dto.RoleIdList ?? [], dto.UserIdList ?? [], cancellationToken);
        }

        private async Task<Announcement> GetChangeableAsync(long id, CancellationToken cancellationToken)
        {
            var announcement = await _announcementRepository.GetAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Announcement));
            if (announcement.Status is not (AnnouncementStatus.Draft or AnnouncementStatus.Scheduled))
            {
                throw new BusinessRuleException(Errors.AnnouncementCannotBeChanged);
            }

            return announcement;
        }

        private static void Normalize(CreateOrUpdateAnnouncementDto dto)
        {
            dto.Title = dto.Title?.Trim();
            dto.LinkUrl = string.IsNullOrWhiteSpace(dto.LinkUrl) ? null : dto.LinkUrl.Trim();
            dto.LinkText = dto.LinkUrl == null || string.IsNullOrWhiteSpace(dto.LinkText) ? null : dto.LinkText.Trim();
            dto.RoleIdList = dto.AudienceType == AnnouncementAudienceType.Roles ? (dto.RoleIdList ?? []).Distinct().ToList() : [];
            dto.UserIdList = dto.AudienceType == AnnouncementAudienceType.Users ? (dto.UserIdList ?? []).Distinct().ToList() : [];
            dto.AttachmentFileRecordIdList = (dto.AttachmentFileRecordIdList ?? []).Distinct().ToList();
        }

        private async Task ValidateAsync(CreateOrUpdateAnnouncementDto dto, SanitizedAnnouncementContent content, CancellationToken cancellationToken)
        {
            var errors = new Dictionary<string, string[]>();
            if (content.IsEmpty)
            {
                errors[nameof(dto.Content)] = [Errors.RequiredField];
            }

            if (!dto.IsInAppEnabled && !dto.IsEmailEnabled)
            {
                errors[nameof(dto.IsInAppEnabled)] = [Errors.AnnouncementChannelRequired];
            }

            if (dto.AudienceType == AnnouncementAudienceType.Roles)
            {
                var notExistingRoleIdList = dto.RoleIdList.Count == 0 ? [] : await _roleRepository.GetNotExistingIdListAsync(dto.RoleIdList, cancellationToken);
                if (dto.RoleIdList.Count == 0 || notExistingRoleIdList.Count > 0)
                {
                    errors[nameof(dto.RoleIdList)] = [Errors.RequiredField];
                }
            }

            if (dto.AudienceType == AnnouncementAudienceType.Users)
            {
                var notExistingUserIdList = dto.UserIdList.Count == 0 ? [] : await _userRepository.GetNotExistingIdListAsync(dto.UserIdList, cancellationToken);
                if (dto.UserIdList.Count == 0 || notExistingUserIdList.Count > 0)
                {
                    errors[nameof(dto.UserIdList)] = [Errors.RequiredField];
                }
            }

            if (dto.LinkUrl != null && !IsValidLink(dto.LinkUrl))
            {
                errors[nameof(dto.LinkUrl)] = [Errors.InvalidAnnouncementLink];
            }

            if (dto.ExpirationTime != null && dto.ExpirationTime <= (dto.ScheduledTime ?? Now))
            {
                errors[nameof(dto.ExpirationTime)] = [Errors.AnnouncementExpirationTooEarly];
            }

            if (errors.Count > 0)
            {
                throw new ModelValidationException(errors);
            }
        }

        private static bool IsValidLink(string link)
        {
            if (link.StartsWith('/'))
            {
                return !link.StartsWith("//", StringComparison.Ordinal) && !link.Contains('\\');
            }

            return Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        }

        private (string Subject, string Body) ComposeMail(Announcement announcement, IReadOnlyCollection<GetAnnouncementFileRecordForViewDto> viewDtoList)
        {
            var apiBaseUrl = HttpContext == null ? string.Empty : $"{HttpContext.Request.Scheme}://{HttpContext.Request.Host}{HttpContext.Request.PathBase}";
            var clientBaseUrl = _clientOptions.BaseUrl.TrimEnd('/');
            var body = new StringBuilder();
            body.Append("<h2>").Append(WebUtility.HtmlEncode(announcement.Title)).Append("</h2>");
            body.Append(_contentSanitizer.ToAbsoluteFileUrls(announcement.Content, apiBaseUrl));
            if (announcement.LinkUrl != null)
            {
                var linkUrl = announcement.LinkUrl.StartsWith('/') ? clientBaseUrl + announcement.LinkUrl : announcement.LinkUrl;
                body.Append("<p><a href=\"").Append(WebUtility.HtmlEncode(linkUrl)).Append("\">")
                    .Append(WebUtility.HtmlEncode(announcement.LinkText ?? L(Messages.AnnouncementNotificationLink))).Append("</a></p>");
            }

            var attachedViewDtoList = viewDtoList.Where(x => !x.AnnouncementFileRecord.IsInline).ToList();
            if (attachedViewDtoList.Count > 0)
            {
                body.Append("<p>").Append(WebUtility.HtmlEncode(L(Messages.AnnouncementNotificationAttachments))).Append("</p><ul>");
                foreach (var attachedViewDto in attachedViewDtoList)
                {
                    body.Append("<li><a href=\"").Append(WebUtility.HtmlEncode(apiBaseUrl + Urls.FileRecord + attachedViewDto.AnnouncementFileRecord.FileRecordId.ToString("D"))).Append("\">")
                        .Append(WebUtility.HtmlEncode(attachedViewDto.FileRecordName)).Append("</a></li>");
                }

                body.Append("</ul>");
            }

            body.Append("<hr><p>").Append(L(Messages.AnnouncementNotificationFooter, clientBaseUrl + Urls.NotificationPreferences)).Append("</p>");
            return (L(Titles.AnnouncementNotification, announcement.Title), body.ToString());
        }

        private static FileRecord CreateFileRecord(string fileName, string contentType, string extension)
        {
            var originalName = Path.GetFileName(fileName ?? string.Empty).Trim();
            var name = Path.GetFileNameWithoutExtension(originalName).Trim();
            if (name.Length == 0)
            {
                name = nameof(Announcement) + "File";
            }

            var maximumNameLength = MaxLengths.MediumText - extension.Length;
            return new FileRecord
            {
                Id = Guid.CreateVersion7(),
                Name = (name.Length > maximumNameLength ? name[..maximumNameLength] : name) + extension,
                OriginalName = originalName.Length == 0 ? null : originalName.Length > MaxLengths.LargeText ? originalName[..MaxLengths.LargeText] : originalName,
                ContentType = contentType
            };
        }

        private async Task FillReadCountsAsync(IReadOnlyCollection<GetAnnouncementForViewDto> viewDtoList, CancellationToken cancellationToken)
        {
            var readCounts = await _announcementRepository.GetReadCountDictionaryAsync(viewDtoList.Select(x => x.Announcement.Id).ToList(), cancellationToken);
            foreach (var viewDto in viewDtoList)
            {
                viewDto.AnnouncementReadCount = readCounts.GetValueOrDefault(viewDto.Announcement.Id);
            }
        }
    }
}