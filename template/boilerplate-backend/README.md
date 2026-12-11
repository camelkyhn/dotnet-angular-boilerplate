# Boilerplate

## Database migrations and seed data

- In the Development environment the API does not apply migrations. It checks for pending migrations at startup and stops with their names until they are applied with `commands/Windows/UpdateDatabase.bat`, or with `sh commands/Unix/UpdateDatabase.sh` on Linux and macOS. The API started from the IDE and the Docker container share the same database, so one run covers both.
- Outside the Development environment the API applies pending migrations at startup. The database must already exist.
- The seed data is applied at startup in every environment after the migrations and only adds missing rows.
- Instances starting at the same time take turns through PostgreSQL advisory locks, so the migrations and the seed data run once and the seed data is applied in a single transaction.

## Database connections

Every API and worker instance keeps its own connection pool. The connection strings limit it with `Maximum Pool Size` to 30 connections for the API and 10 for the worker, so two API instances and a worker stay under the 100 connections of PostgreSQL with room left for the migrations and the tools. The pools of all instances together must stay under `max_connections`, so more instances need smaller pools, a larger `max_connections` or a pooler such as PgBouncer.

The `DatabaseContext` instances are pooled too. `AddDatabase` takes a context from the pool for each scope and gives it the `AppSession` and the `TimeProvider` of that scope, so a request does not build the context and its services again, which cut the memory allocated by a request by more than a third. The context therefore keeps no other state between requests, and a new state must be reset in `Initialize`.

Work that must not run before the data is committed, such as a SignalR message about a new notification, goes through `RunAfterCommitAsync` of a repository. Inside a transaction it waits for the commit, which `CommittedActionInterceptor` reports, and is dropped with a rollback; without a transaction it runs at once.

The other scripts in `commands/Windows` and `commands/Unix` add, remove and unapply migrations.

## Responses

A successful request returns its data directly, a list request returns `items` with `pagination`, and a request without data returns an empty body.

A list page has at most 100 items, and a larger `PageSize` is reduced to 100. A list requested with `IsAllData` is paged by 1000 items, and `pagination.totalCount` counts every matching record, so a client can load the next pages with `PageNumber`, as the export of the client does.

`SortBy` takes a property and an optional `asc` or `desc`. Every list can be sorted by `Id` and its audit fields, and each repository lists its other sortable properties in `SortableProperties`, so a list can not be sorted by a field such as a password hash. Any other value returns 400. Records with equal values keep the order of their ids, so pages do not repeat or skip records.

A failed request returns its HTTP status code with an RFC 9457 `application/problem+json` body. The localized message is in `detail`, its localization key in `code` and the trace of the request in `traceId`, so the trace can be found in the Aspire Dashboard.

- An invalid request returns 400 with the localized messages of each field in `errors`. The model state is checked before every action, and a service reports a field error with `ModelValidationException`.
- A missing session returns 401 and a missing permission 403. An expired refresh session also returns 401.
- A missing record returns 404, a duplicate record 409 and any other broken business rule 422. A service reports them with `NotFoundException`, `AlreadyExistException` and `BusinessRuleException`, which takes a different status code when the rule needs one.
- A rate limited request returns 429 with the `Retry-After` header.
- A request body larger than 1 MB returns 413 and a request that can not be read 400. The limit is the `Kestrel:Limits:MaxRequestBodySize` setting, and the profile image upload has its own larger limit.
- An unexpected exception returns 500. Its type and message are added as `exceptionType` and `exceptionMessage` only in the Development environment.
- An unknown route and every other empty error response are given the same body.

## Account security

- A wrong password counts as a failed attempt. The fifth failed attempt locks the account for 5 minutes, and every further one extends the lockout by 5 minutes up to 30 minutes. The counter is increased in a single database update, so attempts reaching different instances at the same time are all counted. A successful login, a password change and a password reset clear it.
- An email address is trimmed and stored in lower case by the `Email` setter of `User`, so the unique index of the column also rejects an address that differs only in case, and an account is found by its email through the index.
- A user name keeps the case it was given, and PostgreSQL stores its lower case form in the generated `NormalizedUserName` column, whose unique index rejects a user name that differs only in case and finds a taken one.
- A login with an unknown email or a locked account still hashes the password, so the response time does not reveal whether the account exists.
- Registering with the email of an existing account answers like a new registration and hashes the password the same way. Only the owner of the address learns about it: a confirmed account gets a mail with links to log in and to reset the password, and an unconfirmed one gets the confirmation mail again. A taken user name or phone number returns 409, so it can be corrected. The registration is rate limited by IP address and by email.
- The registration and the password reset request need a solved [ALTCHA](https://altcha.org) proof-of-work challenge, which the client gets from `GetBotChallenge` and solves in the background in about a second. The `BotCheck` attribute verifies it with `Altcha.AspNetCore` and returns 422 otherwise. Each solution is accepted once: `AltchaReplayStore` claims it with an atomic `SET NX` in Redis, so it can not be reused on another instance either. The `Altcha:HmacSignatureSecret` and `Altcha:HmacKeySignatureSecret` settings sign the challenges, and the API does not start when either is shorter than 32 bytes.
- The login is rate limited by IP address and by email, and the password change and the two-factor authentication actions by user.
- Access tokens are signed with HMAC-SHA512, and tokens signed with any other algorithm are rejected. The API does not start when the `Authorization:Jwt:Key` setting is shorter than 64 bytes or the `Authorization:EmailToken:Key` setting, which signs the links in the mails, is shorter than 32 bytes.
- Two-factor authentication uses time-based one-time passwords (RFC 6238) with HMAC-SHA256, 6 digits and 30-second periods, which authenticator apps such as Ente Auth, Aegis, 2FAS and Bitwarden support. A code is accepted once and only in the current or a neighbouring period.
- After the password, a user with two-factor authentication receives a 5-minute login token instead of a session and completes the login with a code or a single-use recovery code. A wrong code counts as a failed attempt.
- The secret of the authenticator app is encrypted with AES-GCM using a key derived from the `Authorization:TwoFactor:Key` setting and bound to the user. Changing the key makes every set up two-factor authentication unusable, so keep it. The API does not start when the setting is missing or shorter than 32 bytes, so outside the Development environment give it, for example as the `Authorization__TwoFactor__Key` environment variable.
- Recovery codes are stored as SHA-256 hashes. A user can generate new ones or turn the verification off with the password, and an administrator can turn it off from the user form.
- Every login starts a session, the family of its rotated refresh tokens, which keeps the browser, the IP address and the time of its start. The access token carries the session in the `SessionId` claim. A user can list the sessions and log out of one or every other session.
- A session logged out by the user, a password change or reset, or a reused refresh token is kept in Redis for the lifetime of an access token plus the clock skew, and every request with an access token of that session is rejected, so the logout takes effect on every instance at once.
- A password change or reset, turning two-factor authentication on or off, logging in with a recovery code, generating new recovery codes and deleting the account send a security mail through the outbox in the same transaction as the change.
- A browser keeps a device cookie for a year. A login from a device that the user never used before sends a security mail with the browser, the IP address and the time, except for the first device of the user.
- The new device mail has a link that is valid for 7 days. Opening it and confirming logs out the session of that login, forgets the device and opens the reset password page. A changed security stamp makes the link invalid.
- After the two-factor code, the user can choose not to be asked again on that device for 30 days. A changed security stamp, for example after a password change or turning two-factor authentication off and on, makes every remembered device ask again. The two-factor authentication page lists the remembered devices, and the user can forget one or all of them.
- A user can change their email address with the password. A one-day link is sent to the new address, and the address changes only when it is opened. Then the security stamp changes, which also makes the link single-use, the old address gets a security mail and every session ends.
- Every login attempt of an existing user is kept with its result, browser, IP address and time: a successful login, a wrong password or code, a locked account or an unconfirmed email. Attempts for unknown emails are not kept. A user can page through their login history.
<!-- #if EXTERNAL_LOGIN -->
<!-- #if GEO -->
- A user can download their personal data as a ZIP file with `personal-data.json` and the profile image, which also lists the devices, the external logins and the login history. Deleting the account needs the password: the user is anonymized and soft-deleted, the address, the profile image, the recovery codes, the refresh tokens, the devices, the external logins, the login history, the history of the user and the mails queued for the address are deleted, and every session ends. The seeded `admin` and `support` accounts can not be deleted.
<!-- #else -->
- A user can download their personal data as a ZIP file with `personal-data.json` and the profile image, which also lists the devices, the external logins and the login history. Deleting the account needs the password: the user is anonymized and soft-deleted, the profile image, the recovery codes, the refresh tokens, the devices, the external logins, the login history, the history of the user and the mails queued for the address are deleted, and every session ends. The seeded `admin` and `support` accounts can not be deleted.
<!-- #endif -->
<!-- #else -->
<!-- #if GEO -->
- A user can download their personal data as a ZIP file with `personal-data.json` and the profile image, which also lists the devices and the login history. Deleting the account needs the password: the user is anonymized and soft-deleted, the address, the profile image, the recovery codes, the refresh tokens, the devices, the login history, the history of the user and the mails queued for the address are deleted, and every session ends. The seeded `admin` and `support` accounts can not be deleted.
<!-- #else -->
- A user can download their personal data as a ZIP file with `personal-data.json` and the profile image, which also lists the devices and the login history. Deleting the account needs the password: the user is anonymized and soft-deleted, the profile image, the recovery codes, the refresh tokens, the devices, the login history, the history of the user and the mails queued for the address are deleted, and every session ends. The seeded `admin` and `support` accounts can not be deleted.
<!-- #endif -->
<!-- #endif -->
- Every security event that sends a security mail, except the deletion of the account, is also kept as a notification of the user with its type and the details shown in the client, such as the browser and the IP address of a new device, but never a link with a token. The user lists them from the newest, sees the unread count and marks them as read, and each change is sent through SignalR to the connections of that user only, whose id is taken from the `Id` claim by `UserIdProvider`. The personal data lists the notifications, and deleting the account deletes them.
<!-- #if IMPERSONATION -->
- A user with the `Identity.User.Impersonate` permission, given to the admin role, can act as any other user with a confirmed email. Their own session ends and a session of the user starts, whose access tokens carry the `ImpersonatorId` and `ImpersonatorName` claims, also after a refresh. The impersonated user gets no mail or notification and no login attempt or device is recorded, but every impersonation is kept in `UserImpersonation` with both users, the session, the browser, the IP address and its start and end. Returning ends that session and starts a new session of the impersonator, and logging out also ends the impersonation. A user with the `Identity.UserImpersonation.GetList` permission, given to the admin role, can page through the impersonations, filter them by text and by whether they are still active, and an impersonation is active until it ends or its session is logged out or expires.
<!-- #endif -->

<!-- #if EXTERNAL_LOGIN -->
## External login

A user can log in with Google or Microsoft. Both are turned off by default, so the application runs without any account at the providers, and the client shows only the buttons of the enabled providers.

- `ExternalLoginController` sends the browser to the provider and receives it back through a short-lived `Boilerplate.External` cookie. It then sends the browser to the login page of the client with a protected token of the provider identity in the URL fragment, which no server receives. The token is valid for 5 minutes and accepted once, which Redis enforces with an atomic `SET NX` on every instance.
- The client posts the token to `Account/ExternalLogin`, which finishes the login like a password login: the lockout, the maintenance mode, the two-factor authentication, the remembered devices and the login history apply the same way. Finishing the login with a request from the client keeps the `SameSite=Strict` session and device cookies, which a redirect from the provider would not send.
- An identity of the provider is kept in `Identity.UserLogin`. An identity seen for the first time is linked to the account with the same email only when the provider has verified the address. Google tells it with `email_verified`, and Microsoft is limited to personal accounts, whose addresses Microsoft verifies. A new address creates a confirmed member account without a password, unless the registration is closed or the maintenance mode is on. An account without a password can set one with the forgotten password link.
- Linking an unconfirmed account confirms it and drops its password, because the password may have been chosen by someone who registered the address of another person.

To turn a provider on, register the application at the provider, then set `ExternalLogin:<Provider>:IsEnabled` to `true` and give its `ClientId` and `ClientSecret`. The API does not start when an enabled provider has no client id or secret. Keep the secret out of the settings files: use the user secrets of `Boilerplate.WebAPI` in the Development environment, for example `dotnet user-secrets set "ExternalLogin:Google:ClientSecret" "<secret>" --project Boilerplate.WebAPI`, and the `.env` file of the root repository, for example `ExternalLogin__Google__ClientSecret`, elsewhere.

- Google: in the Google Cloud console, create an OAuth client ID of the web application type under APIs & Services, Credentials, and add `https://localhost:5001/signin-google` and the address of the API in production, followed by `/signin-google`, as authorized redirect URIs. The consent screen needs the `email` and `profile` scopes.
- Microsoft: in the Microsoft Entra admin center, register an application under App registrations for personal Microsoft accounts only, add `https://localhost:5001/signin-microsoft` and the address of the API in production, followed by `/signin-microsoft`, as redirect URIs of the web platform, and create a client secret under Certificates & secrets. The secret expires, so renew it before its end date.

<!-- #endif -->
## File storage

<!-- #if ANNOUNCEMENTS -->
- The uploaded files, such as profile images and announcement files, are kept on the local disk under `FileStorage:RootPath`, and `System.FileRecord` keeps only their name, content type and length. A relative path is resolved from the content root of the application, and `FileStore` writes each file to a folder named after the last two characters of its id.
<!-- #else -->
- The uploaded files, such as profile images, are kept on the local disk under `FileStorage:RootPath`, and `System.FileRecord` keeps only their name, content type and length. A relative path is resolved from the content root of the application, and `FileStore` writes each file to a folder named after the last two characters of its id.
<!-- #endif -->
- A file is written before its record is saved and deleted again when the record can not be saved, and an existing file is never replaced.
- Every API and worker instance must use the same folder, so with several instances it must be a shared volume. In the Development environment the API and the worker share `.containers/files` of the root repository, which the Docker Compose file mounts to `/app/files` of both containers. The database backups do not contain the files, so back up this folder too.

<!-- #if ANNOUNCEMENTS -->
## Notifications and announcements
<!-- #else -->
## Notifications
<!-- #endif -->

<!-- #if ANNOUNCEMENTS -->
- A notification is kept in `System.Notification` with its type. The list can be filtered by read state and by category, which separates announcements from the other notifications, and a user can mark one or every notification as read, delete one or delete every read one.
<!-- #else -->
- A notification is kept in `System.Notification` with its type. The list can be filtered by read state, and a user can mark one or every notification as read, delete one or delete every read one.
<!-- #endif -->
- A user chooses for each notification type whether it is shown in the application and sent by mail. The preferences are kept in `System.NotificationPreference` only when they differ from the default, which enables both channels. The mails of a password change or reset, an email change, turning two-factor authentication off, using a recovery code and deleting the account can not be turned off, so the owner always learns about them.
<!-- #if ANNOUNCEMENTS -->
- An announcement is written once, in a single language, by a user with the `System.Announcement` permissions, given to the admin and support roles. It targets every user, the users of chosen roles or chosen users, is shown in the application, sent by mail or both, and can be scheduled, expire, and be mandatory, which ignores the preferences of the users. The recipient count of an audience can be checked before sending, and a test sends it only to the sender.
- The content is HTML from the client editor. `AnnouncementContentSanitizer` keeps only the allowed formatting, removes scripts, styles, classes and unsafe links together with their contents, opens links in a new tab without a referrer and keeps only images uploaded for the announcement. A plain text summary of at most 280 characters is stored for the lists and the bell.
- An uploaded file is at most 10 MB. A PDF is kept as it is, and an image is converted to WebP and reduced to at most 1600 pixels wide. Files that are not linked to an announcement are deleted by the cleanup job.
- Sending a draft schedules it and composes its mail with absolute file links. A scheduled announcement can be cancelled, and only a draft or a scheduled announcement can be changed. Deleting an announcement also removes it from every inbox.
- The announcement job of the worker delivers the due announcements. Each instance claims different announcements with `FOR UPDATE SKIP LOCKED`, and an announcement claimed by an instance that stops is claimed again after the claim duration. The notifications and the outbox mails of every recipient are written with a single SQL statement each, a user gets an announcement only once, and the mails go only to confirmed addresses. The clients are then told through SignalR, only the recipients when the audience is limited.
<!-- #endif -->

## Application variables

- The settings that are changed while the application runs are kept in `System.ApplicationVariable` as a key and a text value. Every row also keeps its `VariableType`, whether the client may read it without a login and its `ValidatorList`, a `jsonb` list of `VariableValidator` items such as `Required` or `MaxLength`. A new value must fit the type and pass every validator, and the client applies the same validators to its form. The keys are in `Entities.ApplicationVariables`, and `SystemSeeder` adds a missing variable with its default value and updates the type, the visibility and the validators of an existing one without touching its value, so adding or changing a variable needs no migration.
- `IsRegistrationEnabled` closes the registration. `IsMaintenanceModeEnabled` lets only the users with the `System.ApplicationVariable.CreateOrUpdate` permission, given to the admin role, log in and make changes, while `MaintenanceModeFilter` refuses every other request that is not a read, except the actions marked with `AllowDuringMaintenance` such as logging in and out and refreshing the session. `MaintenanceMessage` is shown to the users during the maintenance.
- The variables are cached in Redis, so every instance reads the same values, and a change clears the cache and is sent through SignalR to every client. The support role can list the variables and only the admin role can change them, and every change is kept in the history of the entity.

## Worker

`Boilerplate.Worker` runs the background jobs next to the API and must be started together with it, from the IDE or as the `boilerplate.worker` service of the Docker Compose file in the root repository.

- The API does not send mails itself. It writes them to the `System.OutboxMail` table in the same transaction as the change that needs them, and the outbox mail job of the worker sends them.
- A mail that cannot be sent is retried with a doubling delay and given up after the configured number of attempts, keeping the last error.
- Every worker instance claims different mails with `FOR UPDATE SKIP LOCKED`, so the worker can run as several instances. A mail claimed by an instance that stops is claimed again after the claim duration.
- The refresh token cleanup job deletes the refresh tokens that expired or were revoked before the retention period. They are rejected anyway, while replaced tokens stay until they expire so that their reuse is still detected. Instances running it together delete the same rows without conflicts, so it needs no coordination.
- The outbox mail cleanup job deletes the mails that were sent or given up more than 30 days ago, so their addresses and contents are not kept.
- The user device cleanup job deletes the devices that were not used for a year, when their cookie has expired.
- The login attempt cleanup job deletes the login attempts older than 90 days.
- The file record cleanup job deletes the file records that were soft deleted more than 30 days ago, such as replaced profile images, unless a user still uses them, together with their files on the disk.
- The entity history record cleanup job deletes the history records older than 365 days.
<!-- #if ANNOUNCEMENTS -->
- The notification cleanup job deletes the notifications read more than 90 days ago, those older than 365 days and those whose announcement has expired, and the announcement files that were never linked to an announcement within a day.
<!-- #else -->
- The notification cleanup job deletes the notifications read more than 90 days ago and those older than 365 days.
<!-- #endif -->
<!-- #if ANNOUNCEMENTS -->
- The worker sends its SignalR messages through the Redis backplane of the API, so the announcement job reaches the clients connected to any API instance.
<!-- #else -->
- The worker sends its SignalR messages through the Redis backplane of the API, so they reach the clients connected to any API instance.
<!-- #endif -->
- The jobs are configured under `Jobs` in the settings of the worker. A new job implements `IRecurringJob` and is registered with `AddRecurringJob`.

## Telemetry

The API and the worker export their logs, traces and metrics with OpenTelemetry to the OTLP endpoint of the `OTEL_EXPORTER_OTLP_ENDPOINT` setting. Without the setting, OpenTelemetry is not enabled and the logs are only written to the console.

- In the Development environment the endpoint is the Aspire Dashboard of the Docker Compose file in the root repository, whose user interface runs on `http://localhost:18888`. The Docker containers reach it as `aspire-dashboard`.
- The Aspire Dashboard accepts telemetry only with the local `x-otlp-api-key` header given by the `OTEL_EXPORTER_OTLP_HEADERS` setting. Its ports are bound to the local machine, so the key is not a secret.
- The Aspire Dashboard keeps the telemetry in memory, so it is lost when the container restarts. Only its data protection keys are kept in the root `.containers` folder.
- An outbox mail stores the trace of the request that queued it, so sending the mail in the worker appears in the same trace as the request.
- Database commands are traced only inside a request or a job activity, so the polling of the worker does not fill the traces.
- The SQL of the database commands is logged only for warnings, because logging every command wrote about 175 MB in a minute under load.
- The Docker images publish the API and the worker for Linux and the architecture of the build machine, so they carry only the native libraries of that platform, and the Entity Framework Core design tools are left out of the published files.

## Data protection keys

The API keeps its ASP.NET Core data protection keys in Redis, so every instance uses the same key ring, and encrypts them with the certificate given by the `DataProtection:Certificate` setting as a Base64 PFX value.

- Outside the Development environment the API does not start without the certificate.
- In the Development environment `appsettings.Development.json` gives a certificate that is only for local development, so the API started from the IDE and the API container share the same key ring.
- Outside the Development environment the Docker container reads the certificate from the `DataProtection__Certificate` environment variable.

Create the certificate once and keep it. A new certificate cannot decrypt the keys protected with the previous one.

The following PowerShell command creates a self-signed certificate and copies its value to the clipboard without printing it, ready to be added as `DataProtection__Certificate` to the `.env` file of the root repository:

```powershell
$key = [System.Security.Cryptography.RSA]::Create(3072)
$request = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new("CN=Boilerplate Data Protection", $key, [System.Security.Cryptography.HashAlgorithmName]::SHA256, [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
$certificate = $request.CreateSelfSigned([DateTimeOffset]::UtcNow, [DateTimeOffset]::UtcNow.AddYears(5))
[Convert]::ToBase64String($certificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pkcs12)) | Set-Clipboard
```

To store it as a GitHub Actions secret instead, replace `Set-Clipboard` with `gh secret set DATA_PROTECTION_CERTIFICATE`. On Linux and macOS, run the same lines in PowerShell 7 (`pwsh`).