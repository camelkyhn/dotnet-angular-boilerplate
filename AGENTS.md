# Boilerplate Generator Rules

## Language and style

- Write everything in the repository in English: code, identifiers, documentation, test names and commit messages.
- Do not add explanatory comments to the code. Use naming and structure to express intent.
- Do not add a trailing newline when creating or completely rewriting a file, and preserve the ending of a file when making a small edit.

## Template

- `template/AGENTS.md` holds the rules of the created projects. Follow it for every change inside `template`, using `Boilerplate` and `boilerplate` wherever the project name appears.
- Never write a project specific name, domain, account, key or certificate into the template. Use the tokens listed in `README.md`.
- Mark every piece of code, test, document, localization text, package and setting that belongs to a module with the module symbol, or list it in `template/modules.json` when the file can not hold markers.
- Keep markers on their own lines. When a module removes the last item of a list, an argument list or a statement chain, rewrite the code so that the remaining items still compile, for example by keeping a core item last.
- Keep the template building with every module, and keep each module and every module together removable without warnings, unused usings, unused locals or failing tests.

## Verification

- Run `dotnet test` after changing the tool or the template.
- After changing the template, create a project with every module and one without any module, then build their backends and frontends, run their backend and frontend unit tests, and run `node scripts/tabler-icons.mjs --check` in their frontends.
- For a module change, also create a project without only that module.
- Use separate temporary containers and ports when a check needs a database or Redis, and remove them afterwards.