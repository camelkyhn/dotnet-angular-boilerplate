using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Boilerplate.Storage.Migrations;

/// <inheritdoc />
public partial class _20261211100204_Initial_Migration : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "Geo");

        migrationBuilder.EnsureSchema(
            name: "System");

        migrationBuilder.EnsureSchema(
            name: "Identity");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

        migrationBuilder.CreateTable(
            name: "EntityHistoryRecord",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EntityId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                EntityName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                EntityChangeAction = table.Column<int>(type: "integer", nullable: false),
                EntityPropertyChangeDictionary = table.Column<string>(type: "jsonb", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: true),
                DateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EntityHistoryRecord", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Address",
            schema: "Geo",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FirstLine = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                SecondLine = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                PostalCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                CityId = table.Column<long>(type: "bigint", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Address", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Announcement",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Title = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Content = table.Column<string>(type: "character varying(131072)", maxLength: 131072, nullable: false),
                Summary = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                Severity = table.Column<int>(type: "integer", nullable: false),
                LinkUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                LinkText = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                AudienceType = table.Column<int>(type: "integer", nullable: false),
                RoleIdList = table.Column<List<short>>(type: "smallint[]", nullable: true),
                UserIdList = table.Column<List<int>>(type: "integer[]", nullable: true),
                IsInAppEnabled = table.Column<bool>(type: "boolean", nullable: false),
                IsEmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                IsMandatory = table.Column<bool>(type: "boolean", nullable: false),
                ScheduledTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ExpirationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                RecipientCount = table.Column<int>(type: "integer", nullable: false),
                EmailCount = table.Column<int>(type: "integer", nullable: false),
                ClaimExpirationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EmailSubject = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                EmailBody = table.Column<string>(type: "text", nullable: true),
                SentTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                SenderUserId = table.Column<int>(type: "integer", nullable: true),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Announcement", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "OutboxMail",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ToEmailAddressList = table.Column<List<string>>(type: "text[]", nullable: false),
                Subject = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                Body = table.Column<string>(type: "text", nullable: true),
                IsBodyPlainText = table.Column<bool>(type: "boolean", nullable: false),
                AttemptCount = table.Column<int>(type: "integer", nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                NextAttemptTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                SentTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                FailureTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastError = table.Column<string>(type: "text", nullable: true),
                TraceParent = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                AnnouncementId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMail", x => x.Id);
                table.ForeignKey(
                    name: "FK_OutboxMail_Announcement_AnnouncementId",
                    column: x => x.AnnouncementId,
                    principalSchema: "System",
                    principalTable: "Announcement",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AnnouncementFileRecord",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                IsInline = table.Column<bool>(type: "boolean", nullable: false),
                AnnouncementId = table.Column<long>(type: "bigint", nullable: true),
                FileRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AnnouncementFileRecord", x => x.Id);
                table.ForeignKey(
                    name: "FK_AnnouncementFileRecord_Announcement_AnnouncementId",
                    column: x => x.AnnouncementId,
                    principalSchema: "System",
                    principalTable: "Announcement",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ApplicationVariable",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<short>(type: "smallint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Value = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                IsPublic = table.Column<bool>(type: "boolean", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ValidatorList = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApplicationVariable", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "City",
            schema: "Geo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                StateId = table.Column<int>(type: "integer", nullable: true),
                CountryId = table.Column<short>(type: "smallint", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_City", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Country",
            schema: "Geo",
            columns: table => new
            {
                Id = table.Column<short>(type: "smallint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Country", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "FileRecord",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                OriginalName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ContentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ContentLength = table.Column<int>(type: "integer", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FileRecord", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "User",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FirstName = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                LastName = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FullName = table.Column<string>(type: "text", nullable: true, computedColumnSql: "\"FirstName\" || ' ' || \"LastName\"", stored: true),
                UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true, computedColumnSql: "lower(\"UserName\")", stored: true),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                PhoneNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                PasswordHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                IsEmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                IsSmsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                SecurityStamp = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                IsEmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                IsPhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                IsTwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                TwoFactorSecret = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TwoFactorTimeStep = table.Column<long>(type: "bigint", nullable: true),
                AccessFailedCount = table.Column<short>(type: "smallint", nullable: false),
                IsLockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                LockoutEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                AddressId = table.Column<int>(type: "integer", nullable: true),
                ImageFileRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_User", x => x.Id);
                table.ForeignKey(
                    name: "FK_User_Address_AddressId",
                    column: x => x.AddressId,
                    principalSchema: "Geo",
                    principalTable: "Address",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_User_FileRecord_ImageFileRecordId",
                    column: x => x.ImageFileRecordId,
                    principalSchema: "System",
                    principalTable: "FileRecord",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_User_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_User_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_User_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Notification",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<int>(type: "integer", nullable: false),
                Details = table.Column<List<string>>(type: "text[]", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ReadTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                AnnouncementId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notification", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notification_Announcement_AnnouncementId",
                    column: x => x.AnnouncementId,
                    principalSchema: "System",
                    principalTable: "Announcement",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Notification_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "NotificationPreference",
            schema: "System",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<int>(type: "integer", nullable: false),
                IsInAppEnabled = table.Column<bool>(type: "boolean", nullable: false),
                IsEmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NotificationPreference", x => x.Id);
                table.ForeignKey(
                    name: "FK_NotificationPreference_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Permission",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<short>(type: "smallint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Permission", x => x.Id);
                table.ForeignKey(
                    name: "FK_Permission_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Permission_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Permission_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Role",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<short>(type: "smallint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Role", x => x.Id);
                table.ForeignKey(
                    name: "FK_Role_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Role_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Role_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "State",
            schema: "Geo",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                CountryId = table.Column<short>(type: "smallint", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_State", x => x.Id);
                table.ForeignKey(
                    name: "FK_State_Country_CountryId",
                    column: x => x.CountryId,
                    principalSchema: "Geo",
                    principalTable: "Country",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_State_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_State_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_State_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "UserDevice",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                UserAgent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastLoginTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                TwoFactorRememberedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                TwoFactorSecurityStampHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserDevice", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserDevice_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserImpersonation",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UserAgent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                ImpersonatorUserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserImpersonation", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserImpersonation_User_ImpersonatorUserId",
                    column: x => x.ImpersonatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserImpersonation_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserLogin",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LoginProvider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ProviderKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserLogin", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserLogin_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserLoginAttempt",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ResultType = table.Column<int>(type: "integer", nullable: false),
                UserAgent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserLoginAttempt", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserLoginAttempt_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserRecoveryCode",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UsageTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRecoveryCode", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRecoveryCode_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserRefreshToken",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                IsPersistent = table.Column<bool>(type: "boolean", nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ExpirationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                FamilyExpirationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ReplacementTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                RevocationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                FamilyCreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UserAgent = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserId = table.Column<int>(type: "integer", nullable: false),
                ImpersonatorUserId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRefreshToken", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRefreshToken_User_ImpersonatorUserId",
                    column: x => x.ImpersonatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserRefreshToken_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RolePermission",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RoleId = table.Column<short>(type: "smallint", nullable: false),
                PermissionId = table.Column<short>(type: "smallint", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RolePermission", x => x.Id);
                table.ForeignKey(
                    name: "FK_RolePermission_Permission_PermissionId",
                    column: x => x.PermissionId,
                    principalSchema: "Identity",
                    principalTable: "Permission",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RolePermission_Role_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "Identity",
                    principalTable: "Role",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RolePermission_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_RolePermission_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_RolePermission_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "UserRole",
            schema: "Identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                RoleId = table.Column<short>(type: "smallint", nullable: false),
                CreatorUserId = table.Column<int>(type: "integer", nullable: true),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastModifierUserId = table.Column<int>(type: "integer", nullable: true),
                LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeleterUserId = table.Column<int>(type: "integer", nullable: true),
                DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRole", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRole_Role_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "Identity",
                    principalTable: "Role",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserRole_User_CreatorUserId",
                    column: x => x.CreatorUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserRole_User_DeleterUserId",
                    column: x => x.DeleterUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserRole_User_LastModifierUserId",
                    column: x => x.LastModifierUserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_UserRole_User_UserId",
                    column: x => x.UserId,
                    principalSchema: "Identity",
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Address_CityId",
            schema: "Geo",
            table: "Address",
            column: "CityId");

        migrationBuilder.CreateIndex(
            name: "IX_Address_CreatorUserId",
            schema: "Geo",
            table: "Address",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Address_DeleterUserId",
            schema: "Geo",
            table: "Address",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Address_LastModifierUserId",
            schema: "Geo",
            table: "Address",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Announcement_CreatorUserId",
            schema: "System",
            table: "Announcement",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Announcement_LastModifierUserId",
            schema: "System",
            table: "Announcement",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Announcement_SenderUserId",
            schema: "System",
            table: "Announcement",
            column: "SenderUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Announcement_Status_ScheduledTime",
            schema: "System",
            table: "Announcement",
            columns: new[] { "Status", "ScheduledTime" });

        migrationBuilder.CreateIndex(
            name: "IX_AnnouncementFileRecord_AnnouncementId",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "AnnouncementId");

        migrationBuilder.CreateIndex(
            name: "IX_AnnouncementFileRecord_CreationTime",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "CreationTime");

        migrationBuilder.CreateIndex(
            name: "IX_AnnouncementFileRecord_CreatorUserId",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_AnnouncementFileRecord_FileRecordId",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "FileRecordId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationVariable_CreatorUserId",
            schema: "System",
            table: "ApplicationVariable",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationVariable_Key",
            schema: "System",
            table: "ApplicationVariable",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationVariable_LastModifierUserId",
            schema: "System",
            table: "ApplicationVariable",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_City_CountryId",
            schema: "Geo",
            table: "City",
            column: "CountryId");

        migrationBuilder.CreateIndex(
            name: "IX_City_CreatorUserId",
            schema: "Geo",
            table: "City",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_City_DeleterUserId",
            schema: "Geo",
            table: "City",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_City_LastModifierUserId",
            schema: "Geo",
            table: "City",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_City_Name_Trigram",
            schema: "Geo",
            table: "City",
            column: "Name")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_City_StateId",
            schema: "Geo",
            table: "City",
            column: "StateId");

        migrationBuilder.CreateIndex(
            name: "IX_Country_Code",
            schema: "Geo",
            table: "Country",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Country_CreatorUserId",
            schema: "Geo",
            table: "Country",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Country_DeleterUserId",
            schema: "Geo",
            table: "Country",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Country_LastModifierUserId",
            schema: "Geo",
            table: "Country",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Country_Name_Trigram",
            schema: "Geo",
            table: "Country",
            column: "Name")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_EntityHistoryRecord_DateTime",
            schema: "System",
            table: "EntityHistoryRecord",
            column: "DateTime")
            .Annotation("Npgsql:IndexMethod", "brin");

        migrationBuilder.CreateIndex(
            name: "IX_EntityHistoryRecord_EntityName_EntityId_DateTime",
            schema: "System",
            table: "EntityHistoryRecord",
            columns: new[] { "EntityName", "EntityId", "DateTime" },
            descending: new[] { false, false, true });

        migrationBuilder.CreateIndex(
            name: "IX_FileRecord_CreatorUserId",
            schema: "System",
            table: "FileRecord",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_FileRecord_DeleterUserId",
            schema: "System",
            table: "FileRecord",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_FileRecord_LastModifierUserId",
            schema: "System",
            table: "FileRecord",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Notification_AnnouncementId",
            schema: "System",
            table: "Notification",
            column: "AnnouncementId");

        migrationBuilder.CreateIndex(
            name: "IX_Notification_UserId_CreationTime",
            schema: "System",
            table: "Notification",
            columns: new[] { "UserId", "CreationTime" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_NotificationPreference_UserId_Type",
            schema: "System",
            table: "NotificationPreference",
            columns: new[] { "UserId", "Type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMail_AnnouncementId",
            schema: "System",
            table: "OutboxMail",
            column: "AnnouncementId");

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMail_NextAttemptTime",
            schema: "System",
            table: "OutboxMail",
            column: "NextAttemptTime",
            filter: "\"SentTime\" IS NULL AND \"FailureTime\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Permission_CreatorUserId",
            schema: "Identity",
            table: "Permission",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Permission_DeleterUserId",
            schema: "Identity",
            table: "Permission",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Permission_LastModifierUserId",
            schema: "Identity",
            table: "Permission",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Permission_Name",
            schema: "Identity",
            table: "Permission",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Permission_Name_Trigram",
            schema: "Identity",
            table: "Permission",
            column: "Name")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_Role_CreatorUserId",
            schema: "Identity",
            table: "Role",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Role_DeleterUserId",
            schema: "Identity",
            table: "Role",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Role_LastModifierUserId",
            schema: "Identity",
            table: "Role",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Role_Name",
            schema: "Identity",
            table: "Role",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Role_Name_Trigram",
            schema: "Identity",
            table: "Role",
            column: "Name")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_RolePermission_CreatorUserId",
            schema: "Identity",
            table: "RolePermission",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RolePermission_DeleterUserId",
            schema: "Identity",
            table: "RolePermission",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RolePermission_LastModifierUserId",
            schema: "Identity",
            table: "RolePermission",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_RolePermission_PermissionId",
            schema: "Identity",
            table: "RolePermission",
            column: "PermissionId");

        migrationBuilder.CreateIndex(
            name: "IX_RolePermission_RoleId",
            schema: "Identity",
            table: "RolePermission",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "IX_State_CountryId",
            schema: "Geo",
            table: "State",
            column: "CountryId");

        migrationBuilder.CreateIndex(
            name: "IX_State_CreatorUserId",
            schema: "Geo",
            table: "State",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_State_DeleterUserId",
            schema: "Geo",
            table: "State",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_State_LastModifierUserId",
            schema: "Geo",
            table: "State",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_State_Name_Trigram",
            schema: "Geo",
            table: "State",
            column: "Name")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_User_AddressId",
            schema: "Identity",
            table: "User",
            column: "AddressId");

        migrationBuilder.CreateIndex(
            name: "IX_User_CreatorUserId",
            schema: "Identity",
            table: "User",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_User_DeleterUserId",
            schema: "Identity",
            table: "User",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_User_Email",
            schema: "Identity",
            table: "User",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_User_Email_Trigram",
            schema: "Identity",
            table: "User",
            column: "Email")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_User_FullName_Trigram",
            schema: "Identity",
            table: "User",
            column: "FullName")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_User_ImageFileRecordId",
            schema: "Identity",
            table: "User",
            column: "ImageFileRecordId");

        migrationBuilder.CreateIndex(
            name: "IX_User_LastModifierUserId",
            schema: "Identity",
            table: "User",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_User_NormalizedUserName",
            schema: "Identity",
            table: "User",
            column: "NormalizedUserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_User_PhoneNumber",
            schema: "Identity",
            table: "User",
            column: "PhoneNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_User_UserName_Trigram",
            schema: "Identity",
            table: "User",
            column: "UserName")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_UserDevice_TokenHash",
            schema: "Identity",
            table: "UserDevice",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserDevice_UserId",
            schema: "Identity",
            table: "UserDevice",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserImpersonation_ImpersonatorUserId_StartTime",
            schema: "Identity",
            table: "UserImpersonation",
            columns: new[] { "ImpersonatorUserId", "StartTime" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_UserImpersonation_SessionId",
            schema: "Identity",
            table: "UserImpersonation",
            column: "SessionId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserImpersonation_UserId_StartTime",
            schema: "Identity",
            table: "UserImpersonation",
            columns: new[] { "UserId", "StartTime" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_UserLogin_LoginProvider_ProviderKey",
            schema: "Identity",
            table: "UserLogin",
            columns: new[] { "LoginProvider", "ProviderKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserLogin_UserId",
            schema: "Identity",
            table: "UserLogin",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserLoginAttempt_Time",
            schema: "Identity",
            table: "UserLoginAttempt",
            column: "Time");

        migrationBuilder.CreateIndex(
            name: "IX_UserLoginAttempt_UserId_Time",
            schema: "Identity",
            table: "UserLoginAttempt",
            columns: new[] { "UserId", "Time" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_UserRecoveryCode_UserId_CodeHash",
            schema: "Identity",
            table: "UserRecoveryCode",
            columns: new[] { "UserId", "CodeHash" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserRefreshToken_FamilyId",
            schema: "Identity",
            table: "UserRefreshToken",
            column: "FamilyId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRefreshToken_ImpersonatorUserId",
            schema: "Identity",
            table: "UserRefreshToken",
            column: "ImpersonatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRefreshToken_TokenHash",
            schema: "Identity",
            table: "UserRefreshToken",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserRefreshToken_UserId",
            schema: "Identity",
            table: "UserRefreshToken",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRole_CreatorUserId",
            schema: "Identity",
            table: "UserRole",
            column: "CreatorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRole_DeleterUserId",
            schema: "Identity",
            table: "UserRole",
            column: "DeleterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRole_LastModifierUserId",
            schema: "Identity",
            table: "UserRole",
            column: "LastModifierUserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRole_RoleId",
            schema: "Identity",
            table: "UserRole",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRole_UserId",
            schema: "Identity",
            table: "UserRole",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Address_City_CityId",
            schema: "Geo",
            table: "Address",
            column: "CityId",
            principalSchema: "Geo",
            principalTable: "City",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Address_User_CreatorUserId",
            schema: "Geo",
            table: "Address",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Address_User_DeleterUserId",
            schema: "Geo",
            table: "Address",
            column: "DeleterUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Address_User_LastModifierUserId",
            schema: "Geo",
            table: "Address",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Announcement_User_CreatorUserId",
            schema: "System",
            table: "Announcement",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Announcement_User_LastModifierUserId",
            schema: "System",
            table: "Announcement",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Announcement_User_SenderUserId",
            schema: "System",
            table: "Announcement",
            column: "SenderUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_AnnouncementFileRecord_FileRecord_FileRecordId",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "FileRecordId",
            principalSchema: "System",
            principalTable: "FileRecord",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_AnnouncementFileRecord_User_CreatorUserId",
            schema: "System",
            table: "AnnouncementFileRecord",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ApplicationVariable_User_CreatorUserId",
            schema: "System",
            table: "ApplicationVariable",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ApplicationVariable_User_LastModifierUserId",
            schema: "System",
            table: "ApplicationVariable",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_City_Country_CountryId",
            schema: "Geo",
            table: "City",
            column: "CountryId",
            principalSchema: "Geo",
            principalTable: "Country",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_City_State_StateId",
            schema: "Geo",
            table: "City",
            column: "StateId",
            principalSchema: "Geo",
            principalTable: "State",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_City_User_CreatorUserId",
            schema: "Geo",
            table: "City",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_City_User_DeleterUserId",
            schema: "Geo",
            table: "City",
            column: "DeleterUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_City_User_LastModifierUserId",
            schema: "Geo",
            table: "City",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Country_User_CreatorUserId",
            schema: "Geo",
            table: "Country",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Country_User_DeleterUserId",
            schema: "Geo",
            table: "Country",
            column: "DeleterUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Country_User_LastModifierUserId",
            schema: "Geo",
            table: "Country",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_FileRecord_User_CreatorUserId",
            schema: "System",
            table: "FileRecord",
            column: "CreatorUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_FileRecord_User_DeleterUserId",
            schema: "System",
            table: "FileRecord",
            column: "DeleterUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_FileRecord_User_LastModifierUserId",
            schema: "System",
            table: "FileRecord",
            column: "LastModifierUserId",
            principalSchema: "Identity",
            principalTable: "User",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Address_City_CityId",
            schema: "Geo",
            table: "Address");

        migrationBuilder.DropForeignKey(
            name: "FK_Address_User_CreatorUserId",
            schema: "Geo",
            table: "Address");

        migrationBuilder.DropForeignKey(
            name: "FK_Address_User_DeleterUserId",
            schema: "Geo",
            table: "Address");

        migrationBuilder.DropForeignKey(
            name: "FK_Address_User_LastModifierUserId",
            schema: "Geo",
            table: "Address");

        migrationBuilder.DropForeignKey(
            name: "FK_FileRecord_User_CreatorUserId",
            schema: "System",
            table: "FileRecord");

        migrationBuilder.DropForeignKey(
            name: "FK_FileRecord_User_DeleterUserId",
            schema: "System",
            table: "FileRecord");

        migrationBuilder.DropForeignKey(
            name: "FK_FileRecord_User_LastModifierUserId",
            schema: "System",
            table: "FileRecord");

        migrationBuilder.DropTable(
            name: "AnnouncementFileRecord",
            schema: "System");

        migrationBuilder.DropTable(
            name: "ApplicationVariable",
            schema: "System");

        migrationBuilder.DropTable(
            name: "EntityHistoryRecord",
            schema: "System");

        migrationBuilder.DropTable(
            name: "Notification",
            schema: "System");

        migrationBuilder.DropTable(
            name: "NotificationPreference",
            schema: "System");

        migrationBuilder.DropTable(
            name: "OutboxMail",
            schema: "System");

        migrationBuilder.DropTable(
            name: "RolePermission",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserDevice",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserImpersonation",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserLogin",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserLoginAttempt",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserRecoveryCode",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserRefreshToken",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "UserRole",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "Announcement",
            schema: "System");

        migrationBuilder.DropTable(
            name: "Permission",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "Role",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "City",
            schema: "Geo");

        migrationBuilder.DropTable(
            name: "State",
            schema: "Geo");

        migrationBuilder.DropTable(
            name: "Country",
            schema: "Geo");

        migrationBuilder.DropTable(
            name: "User",
            schema: "Identity");

        migrationBuilder.DropTable(
            name: "Address",
            schema: "Geo");

        migrationBuilder.DropTable(
            name: "FileRecord",
            schema: "System");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
    }
}
