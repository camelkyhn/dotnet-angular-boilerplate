using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Boilerplate.Business.Constants;
using Boilerplate.Business.Helpers.System;
using Boilerplate.Business.Services.System;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Dtos.System.AnnouncementFileRecords;
using Boilerplate.Middleware.Dtos.System.Announcements;
using Boilerplate.Middleware.Dtos.System.Mail;
using Boilerplate.Middleware.Dtos.System.Realtime;
using Boilerplate.Middleware.Entities.System;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Middleware.FilterDtos.System;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SkiaSharp;
using Notification = Boilerplate.Middleware.Entities.System.Notification;

namespace Boilerplate.Tests.Business.Services.System
{
    [TestClass]
    public sealed class AnnouncementServiceTests
    {
        private const long Id = 5L;
        private const string ApiBaseUrl = "https://api.boilerplate.test";
        private const string UserEmail = "member@boilerplate.test";

        private static readonly string AnnouncementMethod = Realtime.Method.EntityChange(nameof(Announcement));
        private static readonly string AnnouncementGroup = Realtime.Group.Entity(nameof(Announcement));
        private static readonly string NotificationMethod = Realtime.Method.EntityChange(nameof(Notification));
        private static readonly Guid InlineFileRecordId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        private static readonly Guid AttachmentFileRecordId = Guid.Parse("66666666-7777-8888-9999-000000000000");

        private ServiceMocks _mocks;
        private AnnouncementService _service;

        private DateTime Now => _mocks.TimeProvider.GetUtcNow().UtcDateTime;

        [TestInitialize]
        public void Initialize()
        {
            _mocks = new ServiceMocks();
            _service = _mocks.CreateAnnouncementService();
            _mocks.Session.UserId = MockUsers.MemberId;
            _mocks.Session.UserEmail = UserEmail;
            _mocks.HttpContext.Request.Scheme = "https";
            _mocks.HttpContext.Request.Host = new HostString("api.boilerplate.test");
            _mocks.AnnouncementRepository.CreateAsync(Arg.Any<Announcement>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var announcement = call.Arg<Announcement>();
                announcement.Id = Id;
                return announcement;
            });
            _mocks.AnnouncementRepository.UpdateAsync(Arg.Any<Announcement>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Announcement>());
            _mocks.AnnouncementRepository.GetReadCountDictionaryAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>()).Returns(new Dictionary<long, int>());
            _mocks.AnnouncementRepository.GetAsSelectedAsync(Id, Arg.Any<Expression<Func<Announcement, GetAnnouncementForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(_ => new GetAnnouncementForViewDto { Announcement = new AnnouncementDto { Id = Id } });
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<short>());
            _mocks.UserRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns(new List<int>());
            _mocks.FileRecordRepository.CreateAsync(Arg.Any<FileRecord>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<FileRecord>());
            _mocks.AnnouncementFileRecordRepository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(_mocks.Transaction);
            _mocks.AnnouncementFileRecordRepository.CreateAsync(Arg.Any<AnnouncementFileRecord>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<AnnouncementFileRecord>());
        }

        [TestMethod]
        public async Task GetAsyncFillsTheFilesRolesUsersAndReadCount()
        {
            var files = new List<GetAnnouncementFileRecordForViewDto> { new() };
            var users = new List<EntityAuditorForViewDto> { new() { Id = MockUsers.MemberId } };
            _mocks.AnnouncementRepository.GetAsSelectedAsync(Id, Arg.Any<Expression<Func<Announcement, GetAnnouncementForViewDto>>>(), Arg.Any<CancellationToken>())
                .Returns(new GetAnnouncementForViewDto { Announcement = new AnnouncementDto { Id = Id, RoleIdList = [MockRoles.MemberId], UserIdList = [MockUsers.MemberId] } });
            _mocks.AnnouncementFileRecordRepository.GetListByAnnouncementIdAsync(Id, Arg.Any<CancellationToken>()).Returns(files);
            _mocks.RoleRepository.GetNameListAsync(Arg.Is<List<short>>(x => x.SequenceEqual(new[] { MockRoles.MemberId })), Arg.Any<CancellationToken>()).Returns(["Member"]);
            _mocks.UserRepository.GetAuditorListAsync(Arg.Is<IReadOnlyCollection<int>>(x => x.SequenceEqual(new[] { MockUsers.MemberId })), Arg.Any<CancellationToken>()).Returns(users);
            _mocks.AnnouncementRepository.GetReadCountDictionaryAsync(Arg.Is<IReadOnlyCollection<long>>(x => x.SequenceEqual(new[] { Id })), Arg.Any<CancellationToken>()).Returns(new Dictionary<long, int> { [Id] = 3 });

            var result = await _service.GetAsync(Id);

            Assert.AreSame(files, result.AnnouncementFileRecords);
            Assert.AreEqual("Member", result.RoleNameList.Single());
            Assert.AreSame(users, result.UserList);
            Assert.AreEqual(3, result.AnnouncementReadCount);
        }

        [TestMethod]
        public async Task GetAsyncFailsForAMissingAnnouncement()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.GetAsync(Id + 1));
        }

        [TestMethod]
        public async Task GetListAsyncFillsTheReadCounts()
        {
            var filterDto = new AnnouncementFilterDto { PageNumber = 1, PageSize = 10 };
            var announcements = new List<GetAnnouncementForViewDto> { new() { Announcement = new AnnouncementDto { Id = 1 } }, new() { Announcement = new AnnouncementDto { Id = 2 } } };
            _mocks.AnnouncementRepository.GetListAsSelectedAsync(filterDto, Arg.Any<Expression<Func<Announcement, GetAnnouncementForViewDto>>>(), Arg.Any<CancellationToken>()).Returns(announcements);
            _mocks.AnnouncementRepository.GetReadCountDictionaryAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>()).Returns(new Dictionary<long, int> { [2] = 4 });

            var result = await _service.GetListAsync(filterDto);

            Assert.AreSame(announcements, result.Items);
            CollectionAssert.AreEqual(new List<int> { 0, 4 }, result.Items.Select(x => x.AnnouncementReadCount).ToList());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncCreatesANormalizedAndSanitizedDraftAndLinksItsFiles()
        {
            var dto = CreateDto();
            dto.Title = "  Maintenance  ";
            dto.Content = $"<p onclick=\"x()\">Planned <img src=\"{ApiBaseUrl}/System/FileRecord/Get/{InlineFileRecordId:D}\"></p>";
            dto.LinkUrl = " ";
            dto.LinkText = "Ignored";
            dto.RoleIdList = [MockRoles.MemberId];
            dto.UserIdList = [MockUsers.MemberId];
            dto.AttachmentFileRecordIdList = [AttachmentFileRecordId, AttachmentFileRecordId];

            var result = await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(Id, result.Id);
            await _mocks.AnnouncementRepository.Received(1).CreateAsync(Arg.Is<Announcement>(x =>
                x.Title == "Maintenance" && x.Status == AnnouncementStatus.Draft && x.LinkUrl == null && x.LinkText == null && x.RoleIdList.Count == 0 && x.UserIdList.Count == 0
                && x.Content == $"<p>Planned <img src=\"/System/FileRecord/Get/{InlineFileRecordId:D}\"></p>" && x.Summary == "Planned" && x.EmailBody == null), Arg.Any<CancellationToken>());
            await _mocks.AnnouncementFileRecordRepository.Received(1).LinkAsync(Id, Arg.Is<IReadOnlyCollection<Guid>>(x => x.SequenceEqual(new[] { InlineFileRecordId })),
                Arg.Is<IReadOnlyCollection<Guid>>(x => x.SequenceEqual(new[] { AttachmentFileRecordId })), Now, MockUsers.MemberId, Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == Id && x.Action == EntityChangeAction.Created), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRecomposesTheMailOfAScheduledAnnouncementAndMovesAPastScheduleToNow()
        {
            var announcement = new Announcement { Id = Id, Status = AnnouncementStatus.Scheduled, ScheduledTime = Now.AddHours(-1) };
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(announcement);
            var dto = CreateDto();
            dto.Id = Id;
            dto.ScheduledTime = Now.AddHours(-1);

            await _service.CreateOrUpdateAsync(dto);

            Assert.AreEqual(Now, announcement.ScheduledTime);
            Assert.AreEqual("AnnouncementNotificationTitle(Maintenance)", announcement.EmailSubject);
            StringAssert.Contains(announcement.EmailBody, "<h2>Maintenance</h2><p>Planned work</p>");
            await _mocks.AnnouncementRepository.Received(2).UpdateAsync(announcement, Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == Id && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        [DataRow(AnnouncementStatus.Sending)]
        [DataRow(AnnouncementStatus.Sent)]
        public async Task CreateOrUpdateAsyncDoesNotChangeAnAnnouncementThatIsSendingOrSent(AnnouncementStatus status)
        {
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement { Id = Id, Status = status });
            var dto = CreateDto();
            dto.Id = Id;

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.CreateOrUpdateAsync(dto));

            Assert.AreEqual(Errors.AnnouncementCannotBeChanged, exception.MessageKey);
            await _mocks.AnnouncementRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(Announcement));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncReportsEveryInvalidField()
        {
            _mocks.RoleRepository.GetNotExistingIdListAsync(Arg.Any<List<short>>(), Arg.Any<CancellationToken>()).Returns(new List<short> { 99 });
            var dto = CreateDto();
            dto.Content = "<p> </p><script>alert(1)</script>";
            dto.IsInAppEnabled = false;
            dto.IsEmailEnabled = false;
            dto.AudienceType = AnnouncementAudienceType.Roles;
            dto.RoleIdList = [99];
            dto.LinkUrl = "javascript:alert(1)";
            dto.ScheduledTime = Now.AddDays(2);
            dto.ExpirationTime = Now.AddDays(1);

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            Assert.AreEqual(Errors.RequiredField, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.Content)].Single());
            Assert.AreEqual(Errors.AnnouncementChannelRequired, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.IsInAppEnabled)].Single());
            Assert.AreEqual(Errors.RequiredField, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.RoleIdList)].Single());
            Assert.AreEqual(Errors.InvalidAnnouncementLink, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.LinkUrl)].Single());
            Assert.AreEqual(Errors.AnnouncementExpirationTooEarly, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.ExpirationTime)].Single());
            await _mocks.AnnouncementRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(Announcement));
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncRequiresExistingUsersForAUserAudience()
        {
            _mocks.UserRepository.GetNotExistingIdListAsync(Arg.Any<List<int>>(), Arg.Any<CancellationToken>()).Returns(new List<int> { 99 });
            var dto = CreateDto();
            dto.AudienceType = AnnouncementAudienceType.Users;
            dto.UserIdList = [MockUsers.MemberId, 99];

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            CollectionAssert.AreEqual(new[] { nameof(CreateOrUpdateAnnouncementDto.UserIdList) }, exception.FieldErrors.Keys.ToArray());
        }

        [TestMethod]
        [DataRow("/Home/Notifications", true)]
        [DataRow("https://example.com/page", true)]
        [DataRow("http://example.com/page", true)]
        [DataRow("//evil.example.com", false)]
        [DataRow("/\\evil.example.com", false)]
        [DataRow("ftp://example.com/file", false)]
        [DataRow("mailto:support@boilerplate.test", false)]
        [DataRow("Home/Notifications", false)]
        public async Task CreateOrUpdateAsyncAcceptsOnlyRelativeAndWebLinks(string linkUrl, bool isValid)
        {
            var dto = CreateDto();
            dto.LinkUrl = linkUrl;

            if (isValid)
            {
                await _service.CreateOrUpdateAsync(dto);
                await _mocks.AnnouncementRepository.Received(1).CreateAsync(Arg.Is<Announcement>(x => x.LinkUrl == linkUrl), Arg.Any<CancellationToken>());
                return;
            }

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));
            Assert.AreEqual(Errors.InvalidAnnouncementLink, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.LinkUrl)].Single());
        }

        [TestMethod]
        public async Task CreateOrUpdateAsyncFailsWithoutCommittingWhenAnAttachmentDoesNotExist()
        {
            _mocks.AnnouncementFileRecordRepository.LinkAsync(Arg.Any<long>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<DateTime>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
                .Returns(new List<Guid> { AttachmentFileRecordId });
            var dto = CreateDto();
            dto.AttachmentFileRecordIdList = [AttachmentFileRecordId];

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.CreateOrUpdateAsync(dto));

            Assert.AreEqual(Errors.AnnouncementFileNotFound, exception.FieldErrors[nameof(CreateOrUpdateAnnouncementDto.AttachmentFileRecordIdList)].Single());
            await _mocks.Transaction.DidNotReceiveWithAnyArgs().CommitAsync();
            await _mocks.RealtimeNotifier.DidNotReceiveWithAnyArgs().SendAsync<EntityChangeDto<long>>(null, null, null);
        }

        [TestMethod]
        public async Task SendAsyncSchedulesADraftNowAndComposesTheMailWithAbsoluteLinks()
        {
            var announcement = new Announcement
            {
                Id = Id,
                Title = "Maintenance <1>",
                Content = $"<p>Planned <img src=\"/System/FileRecord/Get/{InlineFileRecordId:D}\"></p>",
                LinkUrl = "/Home/Notifications",
                Status = AnnouncementStatus.Draft,
                ScheduledTime = Now.AddMinutes(-5)
            };
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(announcement);
            _mocks.AnnouncementFileRecordRepository.GetListByAnnouncementIdAsync(Id, Arg.Any<CancellationToken>()).Returns(
            [
                new GetAnnouncementFileRecordForViewDto { AnnouncementFileRecord = new AnnouncementFileRecordDto { FileRecordId = InlineFileRecordId, IsInline = true }, FileRecordName = "inline.webp" },
                new GetAnnouncementFileRecordForViewDto { AnnouncementFileRecord = new AnnouncementFileRecordDto { FileRecordId = AttachmentFileRecordId }, FileRecordName = "plan & notes.pdf" }
            ]);

            var result = await _service.SendAsync(Id);

            Assert.AreEqual(Id, result.Announcement.Id);
            Assert.AreEqual(AnnouncementStatus.Scheduled, announcement.Status);
            Assert.AreEqual(Now, announcement.ScheduledTime);
            Assert.AreEqual(MockUsers.MemberId, announcement.SenderUserId);
            Assert.AreEqual("AnnouncementNotificationTitle(Maintenance <1>)", announcement.EmailSubject);
            Assert.AreEqual("<h2>Maintenance &lt;1&gt;</h2>"
                + $"<p>Planned <img src=\"{ApiBaseUrl}/System/FileRecord/Get/{InlineFileRecordId:D}\"></p>"
                + $"<p><a href=\"{ServiceMocks.ClientBaseUrl}/Home/Notifications\">{Messages.AnnouncementNotificationLink}</a></p>"
                + $"<p>{Messages.AnnouncementNotificationAttachments}</p><ul><li><a href=\"{ApiBaseUrl}/System/FileRecord/Get/{AttachmentFileRecordId:D}\">plan &amp; notes.pdf</a></li></ul>"
                + $"<hr><p>{Messages.AnnouncementNotificationFooter}({ServiceMocks.ClientBaseUrl}/Home/NotificationPreferences)</p>", announcement.EmailBody);
            await _mocks.AnnouncementRepository.Received(1).UpdateAsync(announcement, Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == Id && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task SendAsyncKeepsAFutureScheduleAndAnExternalLink()
        {
            var scheduledTime = Now.AddDays(1);
            var announcement = new Announcement { Id = Id, Title = "Maintenance", Content = "<p>Text</p>", LinkUrl = "https://example.com/a?b=1&c=2", LinkText = "Read", Status = AnnouncementStatus.Draft, ScheduledTime = scheduledTime };
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(announcement);

            await _service.SendAsync(Id);

            Assert.AreEqual(scheduledTime, announcement.ScheduledTime);
            StringAssert.Contains(announcement.EmailBody, "<p><a href=\"https://example.com/a?b=1&amp;c=2\">Read</a></p>");
            Assert.DoesNotContain(Messages.AnnouncementNotificationAttachments, announcement.EmailBody);
        }

        [TestMethod]
        [DataRow(AnnouncementStatus.Scheduled)]
        [DataRow(AnnouncementStatus.Sending)]
        [DataRow(AnnouncementStatus.Sent)]
        public async Task SendAsyncSendsOnlyADraft(AnnouncementStatus status)
        {
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement { Id = Id, Status = status });

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.SendAsync(Id));

            Assert.AreEqual(Errors.AnnouncementCannotBeSent, exception.MessageKey);
        }

        [TestMethod]
        public async Task SendAsyncFailsWhenTheAnnouncementWouldAlreadyBeExpired()
        {
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement { Id = Id, Status = AnnouncementStatus.Draft, ExpirationTime = Now.AddMinutes(-1) });

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.SendAsync(Id));

            Assert.AreEqual(Errors.AnnouncementExpirationTooEarly, exception.FieldErrors[nameof(Announcement.ExpirationTime)].Single());
            await _mocks.AnnouncementRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default(Announcement));
        }

        [TestMethod]
        public async Task SendAsyncFailsForAMissingAnnouncement()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.SendAsync(Id));
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task CancelAsyncReturnsAScheduledAnnouncementToDraft(bool isCancelled)
        {
            _mocks.AnnouncementRepository.CancelAsync(Id, Arg.Any<CancellationToken>()).Returns(isCancelled);

            if (isCancelled)
            {
                var announcement = await _service.CancelAsync(Id);
                Assert.AreEqual(Id, announcement.Announcement.Id);
            }
            else
            {
                var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.CancelAsync(Id));
                Assert.AreEqual(Errors.AnnouncementCannotBeCancelled, exception.MessageKey);
            }

            await _mocks.RealtimeNotifier.Received(isCancelled ? 1 : 0).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == Id && x.Action == EntityChangeAction.Updated), Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task SendTestAsyncReplacesTheTestNotificationOfTheCurrentUserAndMailsIt()
        {
            Expression<Func<Notification, bool>> expression = null;
            _mocks.NotificationRepository.BulkHardDeleteAsync(Arg.Do<Expression<Func<Notification, bool>>>(x => expression = x), Arg.Any<CancellationToken>()).Returns(1);
            _mocks.NotificationRepository.CreateAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                var notification = call.Arg<Notification>();
                notification.Id = 9;
                return notification;
            });
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement
            {
                Id = Id, Title = "Maintenance", Content = "<p>Text</p>", Status = AnnouncementStatus.Draft, IsInAppEnabled = true, IsEmailEnabled = true
            });

            await _service.SendTestAsync(Id);

            var matches = expression.Compile();
            Assert.IsTrue(matches(new Notification { UserId = MockUsers.MemberId, AnnouncementId = Id }));
            Assert.IsFalse(matches(new Notification { UserId = MockUsers.AdminId, AnnouncementId = Id }));
            Assert.IsFalse(matches(new Notification { UserId = MockUsers.MemberId, AnnouncementId = Id + 1 }));
            await _mocks.NotificationRepository.Received(1).CreateAsync(Arg.Is<Notification>(x =>
                x.UserId == MockUsers.MemberId && x.Type == NotificationType.Announcement && x.AnnouncementId == Id && x.CreationTime == Now), Arg.Any<CancellationToken>());
            await _mocks.OutboxMailManager.Received(1).QueueAsync(Arg.Is<MailDto>(x =>
                x.ToEmailAddressList.SequenceEqual(new[] { UserEmail }) && x.Subject == "AnnouncementNotificationTitle(Maintenance)" && x.Message.StartsWith("<h2>Maintenance</h2><p>Text</p>") && !x.IsBodyPlainText), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendToUserAsync(MockUsers.MemberId, NotificationMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 9 && x.Action == EntityChangeAction.Created), CancellationToken.None);
        }

        [TestMethod]
        public async Task SendTestAsyncUsesOnlyTheEnabledChannels()
        {
            _mocks.Session.UserEmail = null;
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement { Id = Id, Title = "Maintenance", Content = "<p>Text</p>", Status = AnnouncementStatus.Scheduled, IsEmailEnabled = true });

            await _service.SendTestAsync(Id);

            await _mocks.NotificationRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(Notification));
            await _mocks.OutboxMailManager.DidNotReceiveWithAnyArgs().QueueAsync(null);
            await _mocks.RealtimeNotifier.Received(1).SendToUserAsync(MockUsers.MemberId, NotificationMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Deleted), CancellationToken.None);
        }

        [TestMethod]
        [DataRow(AnnouncementStatus.Sending)]
        [DataRow(AnnouncementStatus.Sent)]
        public async Task SendTestAsyncDoesNotTestAnAnnouncementThatIsSendingOrSent(AnnouncementStatus status)
        {
            _mocks.AnnouncementRepository.GetAsync(Id, Arg.Any<CancellationToken>()).Returns(new Announcement { Id = Id, Status = status, IsInAppEnabled = true });

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.SendTestAsync(Id));

            Assert.AreEqual(Errors.AnnouncementCannotBeChanged, exception.MessageKey);
            await _mocks.NotificationRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(Notification));
        }

        [TestMethod]
        [DataRow(0, false)]
        [DataRow(25, true)]
        public async Task DeleteAsyncDeletesTheFilesAndRemovesTheNotificationsFromTheInboxes(int recipientCount, bool isSentToEveryone)
        {
            Expression<Func<AnnouncementFileRecord, bool>> expression = null;
            _mocks.AnnouncementRepository.GetAsSelectedAsync(Id, Arg.Any<Expression<Func<Announcement, Announcement>>>(), Arg.Any<CancellationToken>())
                .Returns(new Announcement { Status = AnnouncementStatus.Sent, RecipientCount = recipientCount });
            _mocks.AnnouncementRepository.DeleteAsync(Id, Arg.Any<CancellationToken>()).Returns(true);
            _mocks.AnnouncementFileRecordRepository.BulkHardDeleteWithFileRecordsAsync(Arg.Do<Expression<Func<AnnouncementFileRecord, bool>>>(x => expression = x), Now, MockUsers.MemberId, Arg.Any<CancellationToken>()).Returns(2);

            await _service.DeleteAsync(Id);

            Assert.IsTrue(expression.Compile()(new AnnouncementFileRecord { AnnouncementId = Id }));
            Assert.IsFalse(expression.Compile()(new AnnouncementFileRecord { AnnouncementId = Id + 1 }));
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(1).SendAsync(AnnouncementGroup, AnnouncementMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == Id && x.Action == EntityChangeAction.Deleted), Arg.Any<CancellationToken>());
            await _mocks.RealtimeNotifier.Received(isSentToEveryone ? 1 : 0).SendAsync(NotificationMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Deleted), CancellationToken.None);
            await _mocks.RealtimeNotifier.Received(isSentToEveryone ? 0 : 1).SendToUserAsync(MockUsers.MemberId, NotificationMethod, Arg.Is<EntityChangeDto<long>>(x => x.EntityId == 0 && x.Action == EntityChangeAction.Deleted), CancellationToken.None);
        }

        [TestMethod]
        public async Task DeleteAsyncDoesNotDeleteAnAnnouncementThatIsSending()
        {
            _mocks.AnnouncementRepository.GetAsSelectedAsync(Id, Arg.Any<Expression<Func<Announcement, Announcement>>>(), Arg.Any<CancellationToken>()).Returns(new Announcement { Status = AnnouncementStatus.Sending });

            var exception = await Assert.ThrowsExactlyAsync<BusinessRuleException>(() => _service.DeleteAsync(Id));

            Assert.AreEqual(Errors.AnnouncementCannotBeChanged, exception.MessageKey);
            await _mocks.AnnouncementRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default);
        }

        [TestMethod]
        public async Task DeleteAsyncFailsForAMissingAnnouncement()
        {
            await Assert.ThrowsExactlyAsync<NotFoundException>(() => _service.DeleteAsync(Id));
        }

        [TestMethod]
        public async Task UploadFileRecordAsyncStoresAPdfAttachmentAsItIs()
        {
            var content = "%PDF-1.7 content"u8.ToArray();

            var result = await _service.UploadFileRecordAsync(new UploadAnnouncementFileRecordDto { File = CreateFile(content, "plan.pdf") });

            Assert.IsFalse(result.IsInline);
            CollectionAssert.AreEqual(content, _mocks.FileStore.Files[result.FileRecordId]);
            await _mocks.FileRecordRepository.Received(1).CreateAsync(Arg.Is<FileRecord>(x =>
                x.Id == result.FileRecordId && x.Name == "plan.pdf" && x.OriginalName == "plan.pdf" && x.ContentType == FileRecords.PdfContentType && x.ContentLength == content.Length), Arg.Any<CancellationToken>());
            await _mocks.Transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UploadFileRecordAsyncDeletesTheStoredFileWhenTheRecordIsNotSaved()
        {
            _mocks.AnnouncementFileRecordRepository.CreateAsync(Arg.Any<AnnouncementFileRecord>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("The database is unavailable."));

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.UploadFileRecordAsync(new UploadAnnouncementFileRecordDto { File = CreateFile("%PDF-1.7 content"u8.ToArray(), "plan.pdf") }));

            Assert.IsEmpty(_mocks.FileStore.Files);
            await _mocks.Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        }

        [TestMethod]
        public async Task UploadFileRecordAsyncConvertsAnImageToWebp()
        {
            var content = MockImages.Create(2400, 1200, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue);
            FileRecord fileRecord = null;
            _mocks.FileRecordRepository.CreateAsync(Arg.Do<FileRecord>(x => fileRecord = x), Arg.Any<CancellationToken>()).Returns(call => call.Arg<FileRecord>());

            var result = await _service.UploadFileRecordAsync(new UploadAnnouncementFileRecordDto { File = CreateFile(content, "../chart.png"), IsInline = true });

            Assert.IsTrue(result.IsInline);
            Assert.AreEqual("chart.webp", fileRecord.Name);
            Assert.AreEqual("chart.png", fileRecord.OriginalName);
            Assert.AreEqual(ImageProcessingHelper.OutputContentType, fileRecord.ContentType);
            var (width, _, format) = MockImages.Describe(_mocks.FileStore.Files[fileRecord.Id]);
            Assert.AreEqual(1600, width);
            Assert.AreEqual(SKEncodedImageFormat.Webp, format);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task UploadFileRecordAsyncRejectsAFileThatIsNotAnImageOrAnAttachedPdf(bool isInline)
        {
            var content = isInline ? "%PDF-1.7 content"u8.ToArray() : "plain text"u8.ToArray();

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UploadFileRecordAsync(new UploadAnnouncementFileRecordDto { File = CreateFile(content, "file.txt"), IsInline = isInline }));

            Assert.AreEqual(Errors.InvalidAnnouncementFile, exception.FieldErrors[nameof(UploadAnnouncementFileRecordDto.File)].Single());
            await _mocks.FileRecordRepository.DidNotReceiveWithAnyArgs().CreateAsync(default(FileRecord));
        }

        [TestMethod]
        public async Task UploadFileRecordAsyncRejectsATooLargeFile()
        {
            var file = new FormFile(new MemoryStream(), 0, FileRecords.MaximumAnnouncementFileLength + 1, nameof(UploadAnnouncementFileRecordDto.File), "plan.pdf");

            var exception = await Assert.ThrowsExactlyAsync<ModelValidationException>(() => _service.UploadFileRecordAsync(new UploadAnnouncementFileRecordDto { File = file }));

            Assert.AreEqual(Errors.AnnouncementFileTooLarge, exception.FieldErrors[nameof(UploadAnnouncementFileRecordDto.File)].Single());
        }

        [TestMethod]
        public async Task GetRecipientCountAsyncCountsTheAudience()
        {
            _mocks.AnnouncementRepository.CountRecipientsAsync(AnnouncementAudienceType.Users, Arg.Is<IReadOnlyCollection<short>>(x => x.Count == 0),
                Arg.Is<IReadOnlyCollection<int>>(x => x.SequenceEqual(new[] { MockUsers.MemberId })), Arg.Any<CancellationToken>()).Returns(1);

            var recipientCount = await _service.GetRecipientCountAsync(new AnnouncementAudienceDto { AudienceType = AnnouncementAudienceType.Users, RoleIdList = null, UserIdList = [MockUsers.MemberId] });
            Assert.AreEqual(1, recipientCount);
        }

        private static CreateOrUpdateAnnouncementDto CreateDto() => new()
        {
            Title = "Maintenance",
            Content = "<p>Planned work</p>",
            Severity = AnnouncementSeverity.Warning,
            AudienceType = AnnouncementAudienceType.AllUsers,
            IsInAppEnabled = true
        };

        private static FormFile CreateFile(byte[] content, string fileName) => new(new MemoryStream(content), 0, content.Length, nameof(UploadAnnouncementFileRecordDto.File), fileName);
    }
}