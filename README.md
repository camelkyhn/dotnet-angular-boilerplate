# .NET and Angular Boilerplate

[![CI](https://github.com/camelkyhn/dotnet-angular-boilerplate/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/camelkyhn/dotnet-angular-boilerplate/actions/workflows/ci.yml?query=branch%3Amaster)
[![Publish](https://github.com/camelkyhn/dotnet-angular-boilerplate/actions/workflows/publish.yml/badge.svg)](https://github.com/camelkyhn/dotnet-angular-boilerplate/actions/workflows/publish.yml)
[![NuGet](https://img.shields.io/nuget/v/DotnetAngularBoilerplate)](https://www.nuget.org/packages/DotnetAngularBoilerplate)
[![NuGet downloads](https://img.shields.io/nuget/dt/DotnetAngularBoilerplate)](https://www.nuget.org/packages/DotnetAngularBoilerplate)
[![License](https://img.shields.io/github/license/camelkyhn/dotnet-angular-boilerplate)](https://github.com/camelkyhn/dotnet-angular-boilerplate/blob/master/LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet)](https://dotnet.microsoft.com)
[![Angular 22](https://img.shields.io/badge/Angular-22-DD0031?logo=angular)](https://angular.dev)

A .NET tool that creates full-stack projects with an ASP.NET Core API, a background worker and an Angular client, and adds entities to them. The created project comes with accounts, two-factor authentication, roles and permissions, live updates through SignalR, light and dark themes, localization, telemetry and tests. `template/FEATURES.md` lists every feature.

## Requirements

- .NET SDK 11
- Node.js 24
- Docker Desktop
- The Entity Framework Core tools: `dotnet tool install --global dotnet-ef`

## Installing

```powershell
dotnet tool install --global DotnetAngularBoilerplate
```

The tool is then available as `dotnet-angular-boilerplate`, and `dotnet tool update --global DotnetAngularBoilerplate` updates it. To install the tool from the repository instead:

```powershell
dotnet pack src/DotnetAngularBoilerplate -c Release -o artifacts
dotnet tool install --global DotnetAngularBoilerplate --add-source artifacts
```

Without installing it, `dotnet run --project src/DotnetAngularBoilerplate -- <command>` runs it from the repository.

## Creating a project

```powershell
dotnet-angular-boilerplate new MyApp --owner my-github-account --domain my-app.com
```

This creates the `my-app` folder with three Git repositories: `my-app` with the Docker Compose file and the shared documents, `my-app-backend` and `my-app-frontend`. The `README.md` of `my-app` describes the first setup.

The project folder must be missing, empty, or hold only the Git repositories of the project, such as empty clones of new GitHub repositories: a repository in `my-app`, and `my-app-backend` and `my-app-frontend` folders that hold only their repositories. Any of the three can be left out. The tool never overwrites or deletes other files and names the first one it finds. The repositories that are already there keep their history and remotes, and when the creation fails, the tool removes only the files it wrote.

| Option | Meaning |
|---|---|
| `-o`, `--output <path>` | The folder to create the project folder in. The current folder by default. |
| `--owner <owner>` | The GitHub account of the repositories, used in the clone commands and the footer. The kebab-case project name by default. |
| `--domain <domain>` | The domain of the application, used in the mail addresses and the production settings. `<kebab-case name>.com` by default. |
| `--backend-name <name>` | The folder and repository name of the backend, for example `my-app-api`. `<kebab-case name>-backend` by default. |
| `--frontend-name <name>` | The folder and repository name of the frontend, for example `my-app-client`. `<kebab-case name>-frontend` by default. |
| `--without <modules>` | Leaves out the given modules, separated by commas. |
| `--no-git` | Does not initialize the Git repositories. |
| `--no-migration` | Does not create the initial migration again after leaving out modules. |

The backend and frontend names may hold lower case letters, digits and single hyphens, and must differ from each other and from the project folder. Give them the names of the GitHub repositories, because the clone commands use them and the end-to-end workflow of the frontend checks out the backend repository by its name. `add-entity` finds the backend by its solution file and the frontend by its `angular.json`, so it works with any names.

Every project gets its own development keys and data protection certificate, so the keys of the template are never shared.

### Modules

`dotnet-angular-boilerplate modules` lists the modules that can be left out:

| Module | Content |
|---|---|
| `impersonation` | Acting as another user, the impersonation banner and the impersonation list. |
| `external-login` | Login with Google and Microsoft accounts. |
| `announcements` | Announcements with the rich text editor, scheduling and delivery by the worker. |
| `geo` | Countries, states and cities with the GeoNames data, their pages and the address of the profile. |

A left out module takes its entities, pages, tests, permissions, localization texts, packages and settings with it. When a module is left out, the tool creates the initial migration again with `dotnet ef`, and shrinks the Tabler icon subset to the icons still in use. It also removes the controllers, actions, properties, query parameters, enum values and types of the left out modules from the NSwag controller proxies, by comparing the backend files with their template versions, so the proxies match what `npm run nswag` creates from the running API. CI regenerates the proxies of a project with every module and one without any module and fails on any difference.

## Adding an entity

Run in the root folder of a created project:

```powershell
dotnet-angular-boilerplate add-entity Product --area Catalog -p Name:string -p "Description:string?:max=2048" -p Price:decimal -p IsActive:bool
```

Quote a property with `?`, because zsh and other shells read it as a file pattern.

| Option | Meaning |
|---|---|
| `--area <Area>` | The area of the entity. An existing area such as `System` or a new one such as `Catalog`. |
| `--plural <Plural>` | The plural name. Derived from the name by default. |
| `--key <type>` | The key type: `int`, `long` or `short`. `int` by default. |
| `-p`, `--property <spec>` | A property as `Name:type`, `Name:type?` for an optional one or `Name:string:max=128`. The types are `string`, `int`, `long`, `short`, `decimal` and `bool`. `Name:string` by default. |
| `--icon <class>` | The Tabler icon of the menu item. `ti-table` by default. |
| `--path <path>` | The root folder of the project. The current folder by default. |

The command adds the entity, its DTOs, filter, repository, service, controller and controller tests, the permissions, the SignalR group, the database set, the mapping, the list page with its form and details dialogs, the route, the menu item and the localization texts. A new area also gets its constant, Angular area module and root route.

The command first checks every name against the project. It refuses an entity, a plural or a new area whose name is already a type, a namespace, a database set, a controller or permission constant, or a framework type that the generated code uses, and a property with the name of its entity. It prepares every change in memory and writes the files only when all of them succeeded, so a refused or failed command leaves the project unchanged. Then:

1. Create and apply the migration in the backend folder with `dotnet ef migrations add Add<Name> --project <Project>.Storage --startup-project <Project>.WebAPI` and `dotnet ef database update --project <Project>.Storage --startup-project <Project>.WebAPI`, or with the scripts in `commands/Windows` or `commands/Unix`.
2. Start the API and run `npm run nswag` in the frontend folder to generate the controller proxy of the entity.
3. Translate the new texts that the command lists for the localization files other than English.

## Developing the template

The `template` folder is a working copy of the boilerplate with `Boilerplate` as the project name. The tool replaces these tokens while it copies the files:

| Token | Replaced with |
|---|---|
| `Boilerplate` | The project name, for example `MyApp` |
| `boilerplate` | The kebab-case project name, for example `my-app` |
| `BOILERPLATE` | The upper case kebab-case name, for mixed-case test data |
| `boilerplate.com` | The domain |
| `boilerplate-owner` | The GitHub account |
| `boilerplate-backend` | The backend name, `<kebab-case name>-backend` by default |
| `boilerplate-frontend` | The frontend name, `<kebab-case name>-frontend` by default |
| `5cc020d9-d2d4-4570-b818-9c37729178bd` | A new user secrets id, so that the projects do not share their user secrets |

The code of a module is marked with its symbol from `template/modules.json`, and the tool removes the markers, keeping or dropping the code between them:

| File | Marker |
|---|---|
| C# | `#if GEO`, `#else`, `#endif` |
| TypeScript, SCSS | `// #if GEO`, `// #else`, `// #endif` |
| HTML, Markdown, XML | `<!-- #if GEO -->`, `<!-- #else -->`, `<!-- #endif -->` |
| YAML | `# #if GEO`, `# #else`, `# #endif` |

A module symbol can only be combined with `||` and `!`. The tool refuses `&&`, parentheses and `#elif` with a module symbol, so an expression it can not evaluate never reaches the created project.

`template/boilerplate-backend/Directory.Build.props` defines the symbols of every module inside a `TEMPLATE` block that the tool always removes, so the template builds with every module in an IDE. `template/modules.json` lists the files of each module and the JSON properties and lines that leave with it, because JSON files can not hold markers. `template/root.gitignore` becomes the `.gitignore` of the root repository. The tests check that every file pattern, JSON property and line of `template/modules.json` still exists in the template, and that the frontend `package-lock.json` keeps every package that is still needed and none that is not when modules are left out.

`build/Template.targets` packs the template into `template.zip` in the output of the tool without the build output, dependencies and local files such as `bin`, `obj`, `node_modules`, `.angular` and `.env`, so building or running the template in place never leaks into the package or the created projects. The archive keeps the long paths of the template out of the tool folder, which Windows could not install without long path support. A test compares the archived files with the files that Git keeps in `template`.

After changing the template, create a project with every module and one without any module, then build both and run their tests:

```powershell
dotnet run --project src/DotnetAngularBoilerplate -- new QaShop -o ../qa-full --no-git
dotnet run --project src/DotnetAngularBoilerplate -- new QaShop -o ../qa-none --no-git --without "impersonation,external-login,announcements,geo"
```

## Tests

`dotnet test` runs the tests of the tool, which also create projects from the template and add entities to them. The workflow of the repository additionally creates both projects above and builds and tests their backends and frontends. It also adds an entity to a project with every module, creates its migration, builds and tests the backend, starts the API with PostgreSQL and Redis to generate the controller proxies, and builds and tests the frontend. On macOS it tests the tool, installs it from its package, creates a project with every module, builds the backend, and tests and builds the frontend. The backend tests need Docker, which the macOS runners do not have.

## Publishing

Pushing a tag such as `v1.2.0` runs the publish workflow, which tests the tool, packs it with the version of the tag and pushes it to nuget.org with trusted publishing. The workflow logs in with the OpenID Connect token of GitHub Actions and gets an API key that is valid for an hour, so the repository keeps no API key. It needs a trusted publishing policy on nuget.org for this repository and the `publish.yml` workflow, and the `NUGET_USER` secret with the nuget.org profile name, not the email address. The workflow publishes only a commit of `master`, and waits until the CI workflow of that commit on `master` has passed. Use a new version every time, because nuget.org does not accept a version twice. The workflow skips a version that is already on nuget.org, so pushing a tag again does not fail.

```powershell
git tag v1.2.0
git push origin v1.2.0
```