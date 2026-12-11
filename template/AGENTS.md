# Boilerplate Project Rules

## Language

- Write everything stored in the codebase in English: code, identifiers, comments, documentation, test names, UI sample texts, and commit messages.

## Identifiers and comments

- Never use `$` in property, method, class, or interface names authored for this project. Choose a plain alternative name. This does not require renaming framework-owned APIs that are only consumed.
- Do not add explanatory comments to the code. Use naming and structure to express intent and put necessary reasoning in the chat reply.

## Awaited calls

- Do not place an awaited call directly inside an `if`, `while`, `for`, `foreach`, or `switch` expression, a method argument, or a member access such as `(await x).Count`. Await the call first, assign its result to a well-named variable, and use that variable instead.
- When the awaited call is the right operand of `&&`, `||`, or `??`, or a branch of a conditional expression, keep the short-circuit behaviour by nesting the call inside an `if` block rather than awaiting it unconditionally.
- In loops that await their condition, await at the top of a `while (true)` loop body and `break` when the result ends the loop.

## File endings

- Do not add a trailing newline or empty line when creating or completely rewriting a file. End the content immediately after its last character.
- When making a small edit, preserve the file's existing ending.

## Repositories

- The root `boilerplate`, `boilerplate-backend`, and `boilerplate-frontend` directories are separate Git repositories. Commit every change in the repository it belongs to.

## Dependencies and security

- Keep npm packages, NuGet packages, and CDN dependencies on current stable releases, pinned to exact versions. Do not use alpha, beta, RC, next, `@latest`, or floating CDN versions. The nginx image follows the mainline branch, the odd minor versions, because nginx recommends it and security fixes reach it first.
- Update CDN integrity hashes when present and verify that icons, classes, and APIs exist in the pinned version before using them.
- Run `npm audit` and `dotnet list package --vulnerable --include-transitive` during dependency upgrades. Use a same-line patched override when a direct dependency still pins a vulnerable transitive dependency, and remove the override after the direct dependency includes the fix.
- Check release notes for breaking changes, then build both projects and run the end-to-end suite after upgrades.
- When the PostgreSQL or Redis image of `compose.yaml` changes, update the same image constants of the Testcontainers tests in `boilerplate-backend/Boilerplate.Tests`, because Dependabot does not see them.
- After upgrading NSwag, compare every template in `boilerplate-frontend/nswag/templates` with the default template of the same name in the new version, carry over upstream changes while keeping the project's customizations, then regenerate the controller proxies.

## Warning-free applications

- Leave frontend and backend build output, browser consoles, and API logs free of warnings and deprecated usages.
- Check development and production frontend builds, the backend build, the running browser console, and API logs after changes.
- Fix causes rather than suppressing warnings with compiler or tooling suppressions. If an unfixable third-party warning must remain, state that explicitly.
- Report warnings found and how they were resolved.

## UI transitions

- Elements that appear, disappear, or push neighbouring content must transition smoothly instead of abruptly changing layout.
- Use Angular `animate.enter` and `animate.leave` with reusable classes in `src/shared/styles/animation.scss`, named `ui-<effect>-enter` and `ui-<effect>-leave`.
- Reuse existing effects where possible. Use 0.3-second durations, ease-out on enter, ease-in on leave, and disable animation under `prefers-reduced-motion: reduce`.
- Preserve measured container heights and loading placeholders where needed to prevent layout jumps. In zoneless code, use `markForCheck()` when asynchronous state updates require it.
- Verify animation behaviour, reduced motion, and final DOM removal at desktop and phone widths.

## Themes and responsive UI

- Every frontend change must look and work correctly in light and dark themes on desktop and mobile.
- Use Bootstrap colour classes and CSS variables rather than hard-coded colours or theme-specific classes that break either theme.
- Before completion, capture and inspect screenshots in both themes at desktop and mobile sizes. Check WCAG contrast ratios: 4.5:1 for normal text and 3:1 for large text.
- For risky changes, also run the end-to-end suite using the dark colour scheme.

## Multi-instance backend

- Every backend feature must work when requests and connections from one user reach different API instances.
- Never keep shared sessions, connections, caches, locks, counters, or similar state only in process memory.
- Use Redis or PostgreSQL for shared state, SignalR Redis backplane for real-time communication, and `IDistributedCache` rather than `IMemoryCache` unless differing per-instance data is safe.
- Coordinate background work so concurrent execution on every instance is safe.
- Mention design choices made specifically for multi-instance support in the final reply.

## Backend class names

- Give a backend class that other classes call for work the suffix of its role below, and rename and move it when its role changes. Do not use other generic suffixes.
- A `...Service` in `Boilerplate.Business/Services` holds the use cases that controllers call.
- A `...Manager` in `Boilerplate.Business/Managers` works with the database, Redis, or another data store, directly or through repositories and stores, for services, jobs, and other managers rather than for controllers. Keep `Handler` for framework handlers of messages, requests, and exceptions, such as `GlobalExceptionHandler`.
- A `...Helper` in `Helpers` works without any data store, such as formatting, parsing, or image processing.
- A `...Repository` in `Boilerplate.Storage/Repositories` queries and changes entities through the database context.
- A `...Store` in `Boilerplate.Storage/Stores`, or in `Boilerplate.WebAPI/Stores` when it implements an interface of a package only the API uses, reads, writes, and deletes values by key in a store such as the distributed cache or the file system, knows no business rules, and is named after its role rather than its technology.
- Classes that send to an external system, such as `MailService` and `RealtimeNotifierService`, and hosted background services such as `RecurringJobService` keep the `Service` suffix.
- A service never calls another service, and managers, helpers, repositories, and stores never call services. Move logic that several services need into a manager. The external system services above are the exception and can be called from anywhere.

## SignalR live updates

- Use one SignalR group and change method per entity. Send only `entityId` and numeric `action`, without the request cancellation token, so aborted requests cannot lose events.
- Allow clients to join only groups defined in `Realtime.GroupPermissions`, using claim and database authorization consistent with `AppAuthorize`.
- A page with list permission subscribes directly through `RealtimeService.listen`. Do not introduce a shared `RealtimeDataTable` helper. Share list loading, searching, paging, and debounced refreshing through one `DataTableHelper` instance per table, so a page with several tables keeps them independent. Keep realtime subscriptions in the page and let them call `requestRefresh()` of the table they refresh.
- Refresh lists from events for every client, including the actor, without an additional list request after the actor's create, update, or delete. Every change refreshes the list.
- Rejoin groups and refresh after reconnection. Restart closed or unstarted connections every five seconds until the session ends.
- Show a persistent `ConnectionLost` toast after three seconds without a connection and replace it with a short `ConnectionRestored` toast after recovery.
- When a page empties beyond the first page, fall back to the previous page from the list response.

## Processes and development data

- Before starting test servers, check ports 4200, 5000, 5001, and 5003. If a port is occupied, ask or use another port.
- Stop only processes started by the agent, using their PIDs. Never kill a process merely because it listens on a port.
- Real create, update, and delete operations are allowed through the local Development API and its PostgreSQL database for end-to-end testing. Prefer clearly named `qa-` test records and clean them up when practical.
- Never write test data to production. Treat any environment that is not clearly Development as off limits.

## Database migrations

- Add, apply, unapply, and remove migrations with the scripts in `boilerplate-backend/commands/Windows`, or with `sh` and the scripts in `boilerplate-backend/commands/Unix` on Linux and macOS.

## Generated code

- Never manually create or edit auto-generated files, including NSwag controller proxies and DTOs.
- Generate them with the project's established generator and configuration after the required API is available.
- If generation is blocked, leave the generated files unchanged, explain the blocker, and ask how to proceed.