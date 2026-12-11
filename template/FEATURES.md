# Boilerplate Features

This document lists everything Boilerplate provides out of the box. The `README.md` files of the three repositories describe how each feature works and how to configure it.

## Technology

| Part | Technology |
|---|---|
| API | ASP.NET Core 11, Entity Framework Core with Npgsql, SignalR with the Redis backplane |
| Worker | .NET 11 hosted service running the recurring jobs |
<!-- #if ANNOUNCEMENTS -->
| Client | Angular 22, zoneless, Bootstrap 5.3, Tabler Icons, Trix, ALTCHA |
<!-- #else -->
| Client | Angular 22, zoneless, Bootstrap 5.3, Tabler Icons, ALTCHA |
<!-- #endif -->
| Data | PostgreSQL 18 with `pg_trgm`, Redis 8, the local disk for the uploaded files |
| Tooling | Docker Compose, Mailpit, Aspire Dashboard, NSwag, xUnit with Testcontainers, Vitest, Playwright, GitHub Actions, Dependabot |

## Accounts

- Registration with email confirmation, protected by an ALTCHA proof-of-work challenge and rate limited by IP address and email. Registering an existing email does not reveal that the account exists.
- Login with email and password, a remember me choice and a return URL.
<!-- #if EXTERNAL_LOGIN -->
- Login with Google and Microsoft, each turned on by a setting. A verified email links the existing account, and a new email creates a confirmed member.
<!-- #endif -->
- Forgotten password and password reset by mail, password change and email change confirmed through a link sent to the new address.
<!-- #if GEO -->
- Profile page with the name, the address with its country, state and city, and a profile image that is cropped in the browser and stored as WebP.
<!-- #else -->
- Profile page with the name and a profile image that is cropped in the browser and stored as WebP.
<!-- #endif -->
- Two-factor authentication with authenticator apps (TOTP), recovery codes and remembered devices for 30 days.
- Session list with the browser, the IP address and the start time, logging out of one session or of every other session.
- Login history with the result, the browser, the IP address and the time of every attempt.
- New device detection with a security mail and a link that ends the session, forgets the device and opens the password reset.
- Security mails and notifications for a password change or reset, an email change, two-factor changes, a used recovery code, new recovery codes, a new device and the account deletion.
- Personal data download as a ZIP file, and account deletion that anonymizes the user and deletes the personal data.

## Security

- Short-lived JWT access tokens signed with HMAC-SHA512 and rotated refresh tokens in an `HttpOnly`, `SameSite=Strict` cookie, with reuse detection that ends the session.
- Revoked sessions are kept in Redis, so a logout takes effect on every API instance at once.
- Account lockout after five failed attempts, growing up to 30 minutes, counted atomically across instances.
- Constant-time answers for unknown emails and locked accounts, so an account can not be discovered by timing.
- Rate limits on the login, the registration, the password reset, the password change and the two-factor actions.
- Two-factor secrets encrypted with AES-GCM, recovery codes stored as hashes, single-use codes and bot check solutions enforced through Redis.
- Security headers including a Content Security Policy, HSTS outside the Development environment, forwarded header support for reverse proxies, and request body size limits.
- Data protection keys shared in Redis and encrypted with a certificate.
- The API refuses to start with missing or too short signing and encryption keys.

## Authorization and administration

- Roles and permissions with seeded `Admin`, `Member` and `Support` roles and the `admin` and `support` users. Each controller action declares its permission with `AppAuthorize`, and the client hides the menu items, pages and buttons the user may not use.
- Administration pages, each with search, sorting, paging, a detail view and create, update and delete forms:
  - Users, with their roles, a profile image and turning their two-factor authentication off.
  - Roles, with assigning permissions to a role and a role to users.
  - Permissions, with assigning a permission to roles.
  - User roles and role permissions, with bulk assignment.
  <!-- #if GEO -->
  - Countries, states and cities.
  <!-- #endif -->
<!-- #if IMPERSONATION -->
- Acting as another user (impersonation) with a banner showing who acts as whom, returning to the own account, and an audit list of every impersonation.
<!-- #endif -->
- Entity history that records every create, update and delete with the changed properties, the user and the time, viewable per record.

<!-- #if ANNOUNCEMENTS -->
## Notifications and announcements
<!-- #else -->
## Notifications
<!-- #endif -->

<!-- #if ANNOUNCEMENTS -->
- An in-application notification inbox with a bell showing the unread count, filters by read state and category, marking as read and deleting.
<!-- #else -->
- An in-application notification inbox with a bell showing the unread count, a filter by read state, marking as read and deleting.
<!-- #endif -->
- Notification preferences per type for the application and mail channels. The critical security mails can not be turned off.
<!-- #if ANNOUNCEMENTS -->
- Announcements written in a rich text editor with uploaded images and PDF files, sent to every user, to chosen roles or to chosen users, in the application, by mail or both.
- Scheduling, expiry, mandatory announcements that ignore the preferences, the recipient count before sending, a test send to the sender and cancelling a scheduled announcement.
<!-- #endif -->
- Content sanitized on the server, keeping only the allowed formatting and the uploaded images.

## Application variables

- Settings changed while the application runs, with a type, validators applied on both the server and the client, and public variables readable without a login.
- Turning the registration on and off.
- A maintenance mode that lets only the administrators make changes and shows a maintenance message to every user.
- Values cached in Redis and pushed to every client through SignalR after a change.

## Live updates

- One SignalR group per entity. Every list page refreshes itself when a record is created, updated or deleted, for every connected user including the one who made the change.
- The groups a client may join are checked against the permissions of the user.
- Reconnection every five seconds, a lost connection toast after three seconds and a restored toast after the recovery, with the groups joined again and the lists refreshed.
<!-- #if ANNOUNCEMENTS -->
- Notifications, application variables and announcements reach the clients connected to any API instance through the Redis backplane.
<!-- #else -->
- Notifications and application variables reach the clients connected to any API instance through the Redis backplane.
<!-- #endif -->

<!-- #if GEO -->
## Geographic data

- About 250 countries, 3,800 states and 162,000 cities seeded from GeoNames (CC BY 4.0), with the attribution shown in the client.
- Trigram indexes for fast searching by name, also on users, roles and permissions.
<!-- #else -->
## Search

- Trigram indexes for fast searching by name on users, roles and permissions.
<!-- #endif -->

## Files

- Uploaded files kept on the disk with their records in the database, written before the record and removed when the record can not be saved.
<!-- #if ANNOUNCEMENTS -->
- Profile images and announcement images converted to WebP and resized, PDF files kept as they are.
<!-- #else -->
- Profile images converted to WebP and resized.
<!-- #endif -->
- Files served by their unguessable id with immutable caching, and unused files deleted by a cleanup job.

## Client interface

- Light and dark themes following the system setting until the user chooses one, with a smooth transition.
- English and Turkish, with the dictionaries served by the API and the language chosen from the navbar.
- A responsive layout with a sidebar menu of expandable groups, built from the permissions of the user, which becomes an offcanvas menu on small screens.
- A data table with server or local paging and sorting, row selection, row actions, column visibility kept per user in the browser, sticky headers and columns, stacked rows on small screens and CSV export in the format of the user's language.
- A select component with single or multiple selection, local or remote search and clearing.
- Modals for confirmations and forms, toasts, a spinner overlay, tooltips, avatars and validation messages under the fields.
- Shared enter and leave animations that respect the reduced motion setting.
- A showcase page with the shared components.

## Background worker

- Mails written to an outbox in the same transaction as the change and sent by the worker with retries and a doubling delay.
<!-- #if ANNOUNCEMENTS -->
- Announcement delivery that writes the notifications and the mails of every recipient with single SQL statements.
<!-- #endif -->
- Cleanup jobs for refresh tokens, sent mails, unused devices, old login attempts, deleted files, old entity history records and old notifications.
- Jobs safe to run on several worker instances through `FOR UPDATE SKIP LOCKED` claims.

## API conventions

- Lists with paging limited to 100 items, export paging of 1000 items, sorting limited to allowed properties and stable ordering.
- RFC 9457 problem details with localized messages, field errors and the trace id.
- An OpenAPI document with enum names, from which NSwag generates the typed client proxies.
- Liveness and readiness health checks at `/health/live` and `/health/ready`, the latter checking PostgreSQL and Redis.

## Operations

- Docker Compose for PostgreSQL, Redis, Mailpit, the Aspire Dashboard, the API, the worker and the client, with memory limits.
- Daily database backups kept for 7 days, with backup and restore scripts.
- OpenTelemetry logs, traces and metrics exported to the Aspire Dashboard, with the trace of a request followed into the worker that sends its mail.
- Multi-instance support for the API and the worker: no shared state in process memory, advisory locks for the migrations and the seed data, Redis for the caches, sessions, rate limits and SignalR.
- Migrations checked at startup in the Development environment and applied at startup elsewhere, with scripts to add, apply, unapply and remove them.
- An nginx image for the client with long caching for hashed files, precompressed files and the API address written at startup.

## Quality

- Backend unit and integration tests, with PostgreSQL and Redis started by Testcontainers, and a coverage report.
- Frontend unit tests with Vitest and end-to-end tests with Playwright, runnable in both themes, mostly against a mocked API and partly against the real API.
- GitHub Actions workflows that build both repositories, run the unit, integration and mocked end-to-end tests, check for vulnerable packages, check the Tabler icon subset and build the Docker images.
- Dependabot updates for the packages, the container images and the actions, with grouped releases and a waiting period.
- Builds, browser consoles and logs kept free of warnings.