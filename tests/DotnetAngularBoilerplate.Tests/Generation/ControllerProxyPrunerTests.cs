using System;
using System.Collections.Generic;
using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class ControllerProxyPrunerTests
    {
        private const string TemplateBackend = """
            public class AccountController
            {
                public LoginResultDto Login([FromBody] LoginDto dto) => null;
            #if IMPERSONATION
                public LoginResultDto Impersonate([FromBody] ImpersonateDto dto) => null;
            #endif
                public NotificationDto GetNotifications(NotificationFilterDto filterDto, CancellationToken cancellationToken) => null;
            }

            public class CityController
            {
                public CityDto Get(int id) => null;
            }

            public class NotificationFilterDto : PaginationFilterDto
            {
                public bool? IsUnread { get; set; }
            #if ANNOUNCEMENTS
                public NotificationFilterCategory? Category { get; set; }
            #endif
            }

            public class NotificationDto
            {
                public long Id { get; set; }
            #if ANNOUNCEMENTS
                public List<AnnouncementFileDto> AnnouncementFiles { get; set; }
            #endif
            }

            public enum NotificationType
            {
                PasswordChanged,
            #if ANNOUNCEMENTS
                Announcement
            #endif
            }
            """;

        private const string OutputBackend = """
            public class AccountController
            {
                public LoginResultDto Login([FromBody] LoginDto dto) => null;
                public NotificationDto GetNotifications(NotificationFilterDto filterDto, CancellationToken cancellationToken) => null;
            }

            public class NotificationFilterDto : PaginationFilterDto
            {
                public bool? IsUnread { get; set; }
            }

            public class NotificationDto
            {
                public long Id { get; set; }
            }

            public enum NotificationType
            {
                PasswordChanged
            }
            """;

        private const string Proxies = """
            import { Injectable } from '@angular/core';

            @Injectable()
            export class AccountControllerProxy {
                login(body: LoginDto | undefined): Observable<LoginResultDto> {
                    return null;
                }

                protected processLogin(response: HttpResponseBase): Observable<LoginResultDto> {
                    return null;
                }

                /**
                 * @param body (optional)
                 * @return OK
                 */
                impersonate(body: ImpersonateDto | undefined): Observable<LoginResultDto> {
                    return null;
                }

                protected processImpersonate(response: HttpResponseBase): Observable<LoginResultDto> {
                    return null;
                }

                /**
                 * @param isUnread (optional)
                 * @param category (optional)
                 * @param pageSize (optional)
                 * @return OK
                 */
                getNotifications(query: { isUnread?: boolean; category?: NotificationFilterCategory; pageSize?: number } = {}): Observable<NotificationDto> {
                    const { isUnread, category, pageSize } = query;
                    let url_ = this.baseUrl + "/Identity/Account/GetNotifications?";
                    if (isUnread === null)
                        throw new globalThis.Error("The parameter 'isUnread' cannot be null.");
                    else if (isUnread !== undefined)
                        url_ += "IsUnread=" + encodeURIComponent("" + isUnread) + "&";
                    if (category === null)
                        throw new globalThis.Error("The parameter 'category' cannot be null.");
                    else if (category !== undefined)
                        url_ += "Category=" + encodeURIComponent("" + category) + "&";
                    return null;
                }
            }

            @Injectable()
            export class CityControllerProxy {
                get(id: number): Observable<CityDto> {
                    return null;
                }
            }

            export class CityDto implements ICityDto {
                id!: number;
            }

            export interface ICityDto {
                id: number;
            }

            export class ImpersonateDto implements IImpersonateDto {
                userId!: number;
            }

            export interface IImpersonateDto {
                userId: number;
            }

            export class LoginDto {
                userName!: string;
            }

            export class LoginResultDto {
                token!: string;
            }

            export class NotificationDto implements INotificationDto {
                id!: number;
                announcementFiles!: AnnouncementFileDto[] | undefined;

                init(_data?: any) {
                    if (_data) {
                        this.id = _data["id"];
                        if (Array.isArray(_data["announcementFiles"])) {
                            this.announcementFiles = [] as any;
                            for (let item of _data["announcementFiles"])
                                this.announcementFiles!.push(AnnouncementFileDto.fromJS(item));
                        }
                    }
                }

                toJSON(data?: any) {
                    data["id"] = this.id;
                    if (Array.isArray(this.announcementFiles)) {
                        data["announcementFiles"] = [];
                        for (let item of this.announcementFiles)
                            data["announcementFiles"].push(item ? item.toJSON() : undefined as any);
                    }
                    return data;
                }
            }

            export interface INotificationDto {
                id: number;
                announcementFiles: AnnouncementFileDto[] | undefined;
            }

            export class AnnouncementFileDto {
                name!: string;
            }

            export enum NotificationFilterCategory {
                Notification = 0,
                Announcement = 1,
            }

            export enum NotificationType {
                PasswordChanged = 0,
                Announcement = 1,
            }

            export class ApiException extends Error {
            }

            function throwException(message: string): Observable<any> {
                return _observableThrow(() => new ApiException(message));
            }
            """;

        private string _pruned;

        [TestInitialize]
        public void Initialize()
        {
            var change = new BackendChange(CSharpTypeReader.Read(TemplateBackend), CSharpTypeReader.Read(OutputBackend));
            _pruned = ControllerProxyPruner.Prune(Proxies.ReplaceLineEndings("\n"), change, new HashSet<string>(["NotificationType"], StringComparer.Ordinal));
        }

        [TestMethod]
        [DataRow("CityControllerProxy")]
        [DataRow("CityDto")]
        [DataRow("impersonate(")]
        [DataRow("processImpersonate")]
        [DataRow("ImpersonateDto")]
        [DataRow("category")]
        [DataRow("NotificationFilterCategory")]
        [DataRow("announcementFiles")]
        [DataRow("AnnouncementFileDto")]
        [DataRow("Announcement = 1")]
        public void TheLeftOutPartsAreRemoved(string removed)
        {
            Assert.DoesNotContain(removed, _pruned);
        }

        [TestMethod]
        [DataRow("export class AccountControllerProxy")]
        [DataRow("protected processLogin(")]
        [DataRow("export class LoginDto")]
        [DataRow("const { isUnread, pageSize } = query;")]
        [DataRow("getNotifications(query: { isUnread?: boolean; pageSize?: number } = {})")]
        [DataRow("     * @param isUnread (optional)\n     * @param pageSize (optional)\n")]
        [DataRow("        if (isUnread === null)")]
        [DataRow("export enum NotificationType {\n    PasswordChanged = 0,\n}")]
        [DataRow("export class ApiException")]
        public void TheRemainingPartsAreKept(string kept)
        {
            Assert.Contains(kept, _pruned);
        }

        [TestMethod]
        public void TheRemovedMembersLeaveNoEmptyLines()
        {
            Assert.Contains("        return null;\n    }\n\n    /**\n     * @param isUnread", _pruned);
            Assert.Contains("    init(_data?: any) {\n        if (_data) {\n            this.id = _data[\"id\"];\n        }\n    }", _pruned);
            Assert.DoesNotContain("\n\n\n", _pruned);
        }

        [TestMethod]
        public void NothingChangesWithoutALeftOutPart()
        {
            var change = new BackendChange(CSharpTypeReader.Read(TemplateBackend), CSharpTypeReader.Read(TemplateBackend));

            var proxies = Proxies.ReplaceLineEndings("\n");

            Assert.AreEqual(proxies, ControllerProxyPruner.Prune(proxies, change, new HashSet<string>(["NotificationType", "NotificationFilterCategory", "LoginDto", "AnnouncementFileDto"], StringComparer.Ordinal)));
        }
    }
}