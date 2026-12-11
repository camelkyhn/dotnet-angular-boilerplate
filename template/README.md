# Boilerplate

Boilerplate is a full-stack application with an ASP.NET Core API, a background worker and an Angular client. It comes with accounts, two-factor authentication, roles and permissions, entity history, file uploads, live updates through SignalR, localization, light and dark themes and telemetry. `FEATURES.md` lists every feature.

The project is split into three Git repositories:

| Repository | Content |
|---|---|
| `boilerplate` | This file, `FEATURES.md`, `compose.yaml` and `.env.Development` |
| `boilerplate-backend` | The API, the worker and their tests. See its `README.md` for the responses, account security, worker, telemetry and data protection keys. |
| `boilerplate-frontend` | The Angular client and its end-to-end tests |

## Requirements

- .NET SDK 11
- Node.js 24
- Docker Desktop
- The Entity Framework Core tools: `dotnet tool install --global dotnet-ef`

## First setup

Clone the backend and the frontend into this folder:

```powershell
git clone git@github.com:boilerplate-owner/boilerplate.git
cd boilerplate
git clone git@github.com:boilerplate-owner/boilerplate-backend.git
git clone git@github.com:boilerplate-owner/boilerplate-frontend.git
```

Trust the ASP.NET Core development certificate and export it for the API container, keeping its password in the user secrets of the API:

```powershell
dotnet dev-certs https --trust
dotnet dev-certs https -ep "$env:APPDATA\ASP.NET\Https\Boilerplate.WebAPI.pfx" -p <certificate-password>
dotnet user-secrets set "Kestrel:Certificates:Development:Password" "<certificate-password>" --project boilerplate-backend/Boilerplate.WebAPI
```

On Linux and macOS, export the certificate to `~/.aspnet/https/Boilerplate.WebAPI.pfx` instead, and tell Docker Compose where the user secrets and the certificate are, for example in `~/.zprofile` or `~/.profile`:

```sh
export DOTNET_USER_SECRETS_PATH="$HOME/.microsoft/usersecrets"
export ASPNET_HTTPS_PATH="$HOME/.aspnet/https"
```

The frontend exports its own copy of the certificate when it starts.

The Development settings live in one place, the `appsettings.Development.json` files of the API and the worker, so the API and the worker behave the same whether they are started from the IDE or in Docker. The containers read the same files and only replace the host names of PostgreSQL, Redis, Mailpit and the Aspire Dashboard with the names of their containers. `.env.Development` only gives the environment name and the database user and password of the PostgreSQL container, which are the same as in the connection string of the settings. `admin@boilerplate.com` logs in with the `AdminPassword` of the settings. These values are only for local development.

Outside the Development environment the containers take their secrets from a `.env` file in this folder, which is not committed and uses the names of the settings, for example `Authorization__Jwt__Key`. Leave it out in the Development environment, because its values would win over the shared settings. Generate a key of at least 32 characters with:

```powershell
[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

On Linux and macOS, `openssl rand -hex 32` does the same.

Start the database and apply the migrations:

```powershell
docker compose --env-file .env.Development up -d postgresql redis mailpit aspire-dashboard
cd boilerplate-backend
commands\Windows\UpdateDatabase.bat
```

On Linux and macOS, run `sh commands/Unix/UpdateDatabase.sh` instead of the last command.

## Running

Run everything in Docker:

```powershell
docker compose --env-file .env.Development up -d --build
```


Or run the API and the worker from the IDE with their `Development` profiles and the client with:

```powershell
cd boilerplate-frontend
npm ci
npm run start-dev
```

The Docker client and `npm run start-dev` both use port 4200, so stop the `boilerplate.web.client` container before starting the client locally. The API from the IDE and the API container also share ports 5001 and 5002.

| Address | Service |
|---|---|
| `https://localhost:4200` | Client (`http://localhost:4200` for the Docker client) |
| `https://localhost:5001/swagger` | API documentation, in the Development environment |
| `http://localhost:8025` | Mailpit, the mails sent by the worker |
| `http://localhost:18888` | Aspire Dashboard, the logs, traces and metrics |

The containers have memory limits in `compose.yaml`, so a leak in one service can not take the memory of the others. Redis keeps at most 192 MB and refuses new writes instead of evicting keys when it is full, because evicting a revoked session or a data protection key would be a security problem.

The API started from the IDE and the API container share the database, the Redis data protection keys, the sessions and the two-factor secrets, so a session started on one keeps working on the other.

## Database backups

The uploaded files are kept in `.containers/files`, outside the database, so copy this folder together with the database backups.

The `postgresql-backup` service writes a backup of the database with `pg_dump` when it starts and then every day to `.containers/backups`, and deletes the backups older than 7 days. `BACKUP_INTERVAL_SECONDS` and `BACKUP_RETENTION_DAYS` in `compose.yaml` change the schedule.

Take a backup at any time with:

```powershell
docker compose --env-file .env.Development exec postgresql-backup sh /scripts/database-backup.sh
```

Stop the API and the worker, then restore a backup, which replaces the objects of the database in a single transaction:

```powershell
docker compose --env-file .env.Development exec postgresql-backup sh /scripts/database-restore.sh /backups/<file>.dump
```

## Tests

- Backend: `dotnet test` in `boilerplate-backend`. The database tests start PostgreSQL with Testcontainers, so Docker must be running.
- Backend coverage: `dotnet test --settings coverage.runsettings --collect "Code Coverage" --results-directory TestResults` measures the code of the `Boilerplate` projects without the migrations and the generated code, and `dotnet tool restore` with `dotnet reportgenerator -reports:"TestResults/**/*.cobertura.xml" -targetdir:TestResults/CoverageReport -reporttypes:Html` writes the report to `TestResults/CoverageReport`. The backend workflow adds the summary to its run and uploads the report.
- Frontend: `npm run e2e` in `boilerplate-frontend` runs the Playwright tests in Microsoft Edge and starts the client when it is not running. Most tests mock the API. The tests named `with the real api` need the API, the worker and Mailpit in the Development environment and read the settings of the backend from the sibling `boilerplate-backend` folder. Set `COLOR_SCHEME=dark` to run the tests in the dark theme.

## Changing the API

- The scripts in `boilerplate-backend/commands/Windows`, or with `sh` the scripts in `boilerplate-backend/commands/Unix`, add, apply, unapply and remove the database migrations. Run them in `boilerplate-backend`.
- After an API change, start the API and run `npm run nswag` in `boilerplate-frontend` to regenerate the controller proxies in `src/shared/controller-proxies`. Do not edit them by hand.

## Dependency updates

- Dependabot checks the packages, the container images and the GitHub actions of the three repositories every Monday and opens pull requests. A new release is proposed after 3 days. Security updates are proposed at once when Dependabot security updates are enabled in the settings of each repository.
<!-- #if ANNOUNCEMENTS -->
- The packages that are released together, such as Angular, Entity Framework Core with Npgsql and OpenTelemetry, come in one pull request. `nswag` and `trix` come in their own pull requests, because the NSwag templates must be compared after an upgrade and Trix gets security fixes often.
<!-- #else -->
- The packages that are released together, such as Angular, Entity Framework Core with Npgsql and OpenTelemetry, come in one pull request. `nswag` comes in its own pull request, because the NSwag templates must be compared after an upgrade.
<!-- #endif -->
- Major versions of .NET, Entity Framework Core, PostgreSQL, Redis and Node are not proposed, because they need a manual upgrade. Major versions of TypeScript are not proposed either, because Angular supports only the versions it names and `ng update` upgrades TypeScript together with Angular.
- The nginx image of `boilerplate-frontend` follows the mainline branch, the odd minor versions, because nginx recommends it and security fixes reach it first.