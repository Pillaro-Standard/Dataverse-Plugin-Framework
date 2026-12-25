# Changelog

## Unreleased

### Agent plugin

- The plugin in `plugin/` (1.1.0) contains everything it asks an agent to follow: the skills `dataverse-plugin-plan` and `dataverse-plugin-build`, the rules and the reference examples, next to the setup skill. Before, it created a solution and handed over to instructions from the NuGet package, which the rules of Claude's plugin directory do not allow. `scripts/Update-AgentPlugin.ps1` generates the copies from the same sources as `ai-sync`, and the PR build checks them.
- The plugin also installs in VS Code with GitHub Copilot: `plugin/plugin.json` is the portable Agent Plugins manifest, generated from the Claude one. The setup skill no longer runs a script from the NuGet package, and `plugin/PRIVACY.md` says what data goes where.
- Fixed: on Windows the plugin could not be installed from GitHub in Claude Code or VS Code, because cloning this repository failed with "Filename too long". The VSIX template project moved to `templates/VisualStudio.Vsix`, and the PR build checks the length of paths.
- 1.1.1 meets the rules Claude's plugin directory has for a publisher without Verified status: the rules are in `references/framework-rules.md` instead of `AGENTS.md`, the examples are Markdown files, the instructions have no path patterns in their front matter, and the skills pre-approve a plain `Read` instead of one limited to a path, and the privacy page moved to `docs/ai/plugin-privacy.md`. `claude plugin validate` reports none of this, so `scripts/Update-AgentPlugin.ps1` checks it.

## 1.3.0

AI instructions for Claude Code, GitHub Copilot and Codex ship with the framework, the CLI can check registration metadata offline, and the templates are fixed. There are no breaking changes for a project on 1.2.2. A project created from template 1.0.3 or older does not get the template fixes by updating the package: see *Templates* below, `ProxyTypesAssemblyAttribute` first, because without it early-bound calls fail at runtime.

### Pillaro.Dataverse.PluginFramework

- The generated `Tools/EarlyBound/EarlyBoundSettings.json` now defaults `namespace` to the project's root namespace instead of `<RootNamespace>.EarlyBound`. With the suffix, the documented `Tasks/<Entity>/` layout breaks the canonical `Logic.Contact.Fields.X` form: from inside `YourSolution.Logic.Tasks.Contact`, `Logic.Contact` does not reach a type living in `YourSolution.Logic.EarlyBound`, so the reference code did not compile in a project generated from the template. `/examples` already generated into the root namespace. The file is created only when missing, so existing projects keep their setting.
- The package generates `Tools/AI/SyncAiInstructions.bat` (and `.ps1`), which runs `pillaro-dv ai-sync` from the package, so a solution gets the AI instructions of the framework version it uses. `PillaroGenerateAiTools=false` turns it off.

### Pillaro.Dataverse.PluginFramework.Cli

- `pillaro-dv manifest`, `validate` and `diff` are routed and listed in the help. The three commands were fully implemented but unreachable, because the router dispatched only `deploy`. `manifest` and `validate` run without a Dataverse connection and exit non-zero on failure, which gives CI and AI agents an offline check of registration metadata.
- New `pillaro-dv ai-sync` writes the framework's AI instructions for Claude Code, GitHub Copilot and Codex into a solution, offline. The instructions are embedded in the CLI, so they always match the package version. `AGENTS.md`, `CLAUDE.md` and `.github/copilot-instructions.md` keep the team's own content: only the block between `pillaro:begin` and `pillaro:end` is replaced. The rules (`.pillaro/ai/`), the Copilot instructions (`.github/instructions/dataverse-plugin-*`) and the two workflow skills (`dataverse-plugin-plan` and `dataverse-plugin-build` in `.claude/skills/` and `.agents/skills/`) are managed and overwritten; files a newer version no longer ships are removed. `.pillaro/project-setup.md` is created once from the projects found. `--check` changes nothing and exits with 3 when the instructions are out of date. The solution root is the nearest folder with `.git`, a `.sln` or a `.slnx`, so a solution inside a larger repository is synced on its own. `--check` also fails when `.pillaro/ai/manifest.json` is missing or outdated, and a malformed option (`--check true`, a path option without a folder) stops with exit code 2 before anything is written. The manifest is a committed file anyone can edit, so a sync removes only files inside the managed folders: an entry outside them (the team's own file, a `..` path, an absolute path) is reported as `ignored`, never deleted, and dropped from the manifest. A sync also refuses, with exit code 1, to write or remove through a symbolic link or junction inside the solution, so a committed link cannot send it outside the solution. The markers count only as whole lines outside fenced code, so a team's text that mentions them is kept; a file with a missing, repeated or reversed marker is refused and left as it is. A team file that is not UTF-8 is refused instead of being rewritten with its accented characters lost, and an existing BOM and CRLF line endings are kept. Every path is checked and every file read before the first write, files are written through a temporary file, a manifest entry that differs only in letter case no longer removes the shipped file, and `SyncAiInstructions.ps1 -Root` resolves a relative folder against the caller's folder.
- `pillaro-dv deploy` can be held to one environment. `profiles.<name>.expectedEnvironmentUrl` in `PillaroSettings.json` names the only environment the profile may deploy to; when the connection points at another one, the command stops before it writes anything. The new option `--require-expected-environment` also refuses a profile that names none, which is how AI agents deploy. Without the setting and the option nothing changes. The output now names the environment it deployed to.

### Pillaro.Dataverse.PluginFramework.Testing

- `TestFixture` verifies the connected environment before any test runs. When the new optional `ExpectedEnvironmentUrl` setting is present, a connection string pointing at a different host stops the run with an explicit error instead of creating and deleting test data there. Without the setting nothing changes.

### Templates

- The `Plugins` project declares `[assembly: ProxyTypesAssemblyAttribute]`. `pac modelbuilder` puts the attribute into the `Logic` project, but ILMerge keeps only the primary assembly's attributes, so the merged plugin DLL lost it and the sandbox rejected every early-bound type at runtime: LINQ reads failed with *... is not a known entity type* and early-bound writes with *the deserializer has no knowledge of any type that maps to this name*. Nothing failed at build time. Verified against a live environment: the same task failed with both errors and passed after adding only the attribute.
- The `Logic` project sets `EnableDefaultCompileItems` to `false` explicitly. `EnableDefaultItems=false` alone does not propagate to it in time for the framework package's `EarlyBound\**\*.cs` include, so generated early-bound classes were silently left out of the build until a task referenced one.
- A freshly generated project builds with zero warnings: `GenerateDocumentationFile` is gone from the `Logic` project, which reported ten `CS1591` for the scaffolded example files.
- The early-bound tooling is generated only in `Logic` (`PillaroGenerateEarlyBoundTools=false` in `Plugins`), so it can no longer be run from the wrong project.
- Projects created in Visual Studio no longer get a doubled `Logic` in their namespaces (`Contoso.Crm.Logic.Logic.Plugins`), and `StepPrefix` is the solution's name instead of `Contoso.Crm.Logic`, the same as with `dotnet new`. The doubled namespace built, but inside it `Logic.Contact.Fields.X`, the form the AI instructions and the examples use, failed with CS0234 once early-bound classes were generated. In a project created from the Visual Studio template 1.0.3 or older, replace `.Logic.Logic` with `.Logic` in the `Logic` project. The template validation now checks the generated namespaces.
- `ExamplePlugin` gets new step ids for every generated project. The ids were fixed in the template source, so every project created from it registered the same two steps: deploying a second project to the same environment took over the first project's steps. The `dotnet new` template now generates them (`guid1`/`guid2` symbols) and the Visual Studio template uses `$guid1$`/`$guid2$`.
- A solution created with `dotnet new` has the AI instructions from the start — the output of `pillaro-dv ai-sync`, committed as a snapshot in the template source and checked by the PR build (`scripts/Update-TemplateAiInstructions.ps1`). The Visual Studio template cannot create files in the solution root; its `Logic/README.md` tells the user to run `Tools\AI\SyncAiInstructions.bat` once. Its links into this repository point at the release tag of the framework version the generated projects reference (main for a pre-release), the same as the packaged CLI renders them, so `ai-sync --check` reports a fresh solution as up to date. The seven reference copies of the examples (`.pillaro/ai/examples/*.cs.txt`) were caught by the root `*.txt` ignore rule and missing from the repository; they are tracked now, and the template package test checks every file the snapshot's manifest lists.
- The template build pipeline requires `frameworkVersion` for `packageType: rc` too, not only for `release`, and rejects a blank value before it builds anything. A release candidate built without it would have shipped the current AI instructions with an older framework version.
- The template test projects include `appsettings.Development.json` only when it exists. The file is git-ignored for the connection string it holds, so a clean checkout failed to build with MSB3030. Both template smoke builds now run without it.
- The Visual Studio template puts a `.gitignore` into the `Tests` project, so `appsettings.Development.json`, the file meant for a local connection string, no longer goes into the first commit. In a project created from template 1.0.3 or older, by either template, add the file to `.gitignore`; if it was already committed with a connection string, run `git rm --cached` on it and replace the client secret.
- The `dotnet new` template ships a `.gitignore`. Without one, `bin/`, `obj/` and `appsettings.Development.json` — the file meant for a local connection string — went into the first commit. Generated early-bound classes stay tracked on purpose: CI cannot regenerate them without access to an environment.

### Examples

- `SummarySync` no longer validates `scheduledstart`, which the task never read and the step never filtered on, so a change to it alone could never trigger the task.
- `UpdateAddressLabel` uses the same forms as the other example tasks: primary constructor, collection expressions, `ctx.Message == "Update"` and the `PreImage` property.
- `ContactPlugin.Register` selects all attributes with typed selectors.
- Create steps no longer declare filtering attributes, in the examples, in the template's `ExamplePlugin` and in the documentation. A Create step runs on every Create whatever its filter says, so the filter suggested a condition that never applied. The tasks already decide in their validation chain; behaviour is unchanged.
- `ArchiveDeletedContact` checks for a parent account in its validation chain instead of returning early from `DoExecute()`. Deleting a contact without a parent account still records nothing and still succeeds for the user; the task is now logged as `NotValid` with the reason instead of `Success`, so the task statistics show that it did not apply. `ArchiveDeletedContact` and `RecordJobTitleChange` use primary constructors like the other example tasks.
- Every plug-in step is named by coordinates, `{StepPrefix} {entity} {Message} {Stage} {Mode}`, with `StepPrefix` a constant on the solution `PluginBase` (`Pillaro Examples`, `Pillaro Framework`, and the project name in the templates). This covers all example steps, the new Delete step, and the framework's own autonumbering step, which becomes `Pillaro Framework pl_AutoNumbering_GetNewNumber PostOperation Synchronous`. The next deployment or export of `PillaroPluginFrameworkExamples` and `PillaroFramework` renames the registered steps; steps are matched by id, so they are updated in place, never duplicated.
- The `ValidateNames` tests were commented out; they run again (7 tests, passing against the examples environment) and assert the rejection synchronously.
- Test folders mirror `Tasks/<Entity>/`: `Tests/Contacts` → `Tests/Contact`, `Tests/Tasks` → `Tests/Task`, with namespaces to match, and `AutoNumberingTest`/`SummarySyncTest` are now `AutoNumberingTests`/`SummarySyncTests`. Inside these namespaces the entity types are written `Logic.Contact` and `Logic.Task`, because the bare names now resolve to the namespaces.

### Claude Code plugin

- New Claude Code plugin marketplace in this repository (`.claude-plugin/marketplace.json`) with the `dataverse-plugin-framework` plugin: `/plugin install dataverse-plugin-framework --marketplace Pillaro-Standard/Dataverse-Plugin-Framework`. Its one skill creates a solution from the template, or updates the framework in an existing one and adds the instructions, fills in the dev environment settings and starts the plan. It shows the commands and asks before it changes anything. The workflow skills and rules stay in the package, so they always match the framework version the solution uses.

### Documentation

- Added AI coding-agent instructions: `AGENTS.md` as the entry point, a rule catalog with stable IDs in `docs/ai/rules/`, exact verification commands in `docs/ai/verify.md`, and `docs/ai/analysis-workflow.md`, which takes a consultant's plain-language requirement to a reviewable plan (plugins, tasks, steps, tests) before any code is written. The rules were exercised end to end: a project generated from the template, a plan, failing tests, implementation and deployment to a live environment, with integration tests passing. Several findings above came out of that run.
- The instructions were checked with a blind run: a fresh agent with only the copied instructions and a consultant's four requirements, in a project generated from the template. It met 12 of 15 plan criteria and 8 of 9 implementation criteria. From its findings, `AGENTS.md` now states which framework version each feature needs, how to reach the CLI bundled in the package (and what to do while it only has `deploy`), and the mandatory plan format; the testing rules no longer carry a real person's initials as the example `Owner`; and the data-access rules cover reading security roles.
- The GitHub Copilot instructions and prompts (`.github/copilot-instructions.md`, `.github/instructions/`, `.github/prompts/`, `.github/project-setup.md`) moved into this repository from the separate `Dataverse-Plugin-Framework-AI` repository, which used to be copied into `.github/` and ignored here. They now version together with the rules they apply, and were rewritten to match them: one prompt per review checkpoint (plan, tests first, implementation), instructions scoped by file path to plugins, tasks, tests and all C# code, each a short digest of its rule file with the rule IDs. Contradictions with the rules were removed — among them that tests never clean up after themselves, test names in a different pattern than the plan, the plugin class placed in `Features/`, registration without `Register(...)`, and a wrong path to `EarlyBoundSettings.json`.
- The AI rules describe a rejecting task the way `ValidateNames` is written: the validation chain decides when the task runs (the attributes it guards changed), and checking the business rule is the task's own work in `DoExecute()`, ending with `DataverseValidationException`. The rules previously required such a task to reject in the chain and leave `DoExecute()` empty.
- Fixed AI rules that disagreed with the code, found while checking the Copilot files against it: `ThrowWithError(...)` throws `InvalidPluginExecutionException` and ends as `Error`, so it is not a business rejection (the rules said it ends `Success`); task code samples used `Contact.Fields.X`, which does not compile inside the `Tasks.Contact` namespace, and now use `Logic.Contact.Fields.X` as `/examples` do; the plugin sample registered tasks without declaring their steps; the `ExpectedEnvironmentUrl` check runs only when the setting is present; and new rule PF-BUILD-007: a new file must be added to a project that lists its compile items explicitly, or it is silently not built.
- The three Copilot prompts became two skills in `ai/skills/`, the one format Claude Code, GitHub Copilot and Codex all read: `dataverse-plugin-plan` writes the plan a person approves, `dataverse-plugin-build` then carries out all approved tasks without stopping between them — tests first, implementation, offline checks, deployment to the dev environment, tests. 1.3.0-rc.4 and older had three skills (`pillaro-plan`, `pillaro-tests`, `pillaro-implement`) and `.github/instructions/pillaro-*`; `ai-sync` removes them.
- AI agents deploy to the dev environment themselves, generate new step and image IDs with `New-Guid`, and generate missing early-bound types with `pac modelbuilder --environment` (PF-PROC-005, PF-REG-003, PF-DATA-007). The rules used to leave all three to a developer. The permission is the committed `expectedEnvironmentUrl`; test, UAT and production stay with the team's pipeline. Checked in Claude Code from a fresh template solution: three requirements and then a change request, each planned, built, deployed to a dev environment and tested there without a manual step after the plan was approved (26 of 26 tests). GitHub Copilot and Codex were checked on the planning step. The consumer edition of `AGENTS.md`, `CLAUDE.md` and `copilot-instructions.md` is in `ai/entry/`; text that applies only to this repository is marked `pillaro:framework-only` and left out of it.
- The AI rules and skills were corrected against the framework's behavior: an Update step runs when a column is *submitted*, not only when it changes, so the worked example R1 compares with a pre-image and tests a resubmitted value (PF-TASK-009); a queued update reaches the target only for `ServiceUser.User` and only after all tasks ran, so a value a later task needs is assigned to `ContextEntity` (PF-DATA-010), and direct writes in a synchronous step are rolled back with the operation too; all basic checks and `WithValidation` run even after one failed, so predicates must tolerate a missing image (30-validation); `ThrowWithWarning`'s predicate receives the `TaskContext`; rejection tests are required only where the plan defines a rejection, other tasks get a no-change test (PF-TEST-005); the environment check depends on the separate `Pillaro.Dataverse.PluginFramework.Testing` package in the test project (PF-ENV-006); literal attribute names belong only to the shipped template example (PF-DATA-009); a Create+Update registration declares a step per message; the fast loop builds `Logic`, `Plugins` and the tests, checks each exit code, and compares the manifest with the plan. Real step IDs in the plugin documentation were replaced by the all-zero placeholder. `docs/ai/skill-acceptance.md` holds seven scenarios to check the skills in every assistant.
- Added [Build plugins with AI](docs/ai/README.md), the user guide to the AI instructions: how to get them into a solution, what to set up once, and how to plan and build. The root README introduces it near the top, and the documentation hub, Getting Started, the package and template READMEs and the Marketplace page link to it.
- Added `docs/comparison.md`, which compares the framework with the vanilla SDK, spkl and XrmBedrock.
- The skills were run unattended in Claude Code, GitHub Copilot and Codex: six scenarios each (the four-requirement use case in two rounds, a resubmitted value, a missing early-bound type, an asynchronous related update, a Custom API, an old Testing package), in a solution generated from the template. Every result built with zero warnings and passed `validate`; no tool invented a GUID; the first scenario was deployed to a dev environment, where its integration tests passed except one in one tool. The rules now cover what the runs got wrong: on Create the target holds only the submitted columns, so a rule that requires a value must not be gated by `EntityWithAtLeastOneAttribute`; a new rejection can break older tests of other tasks on the same entity, which the plan lists and the test step adapts; filtering attributes have no effect on Create; `WithBothImage(...)` is one image; `OnMessage(...)` for a Custom API needs its own GUID; asynchronous no-change tests wait too, and every no-change test asserts on the record the task would have written; every open question in a plan carries the narrowest recommended answer and never adds a trigger the requirement does not name; the template's `ExamplePlugin` is removed, not extended, once real plugins arrive; and the asynchronous test example passes the test's cancellation token.
- `docs/tests/testing.md` asserted a business rejection with `Assert.Throws<InvalidPluginExecutionException>`, which never passes on the client side, where the rejection arrives as `FaultException<OrganizationServiceFault>`; the same example read columns with `ColumnSet(nameof(...))`, which produces property names instead of logical names. Both fixed.
- The example in `docs/plugins/plugin-registration-api.md` declares the Create PreOperation step that `UpdateAddressLabel` is registered for. Without it, a plugin copied from the example never set the address label on Create, and `validate` could not notice the missing step.
- Fixed documentation that disagreed with the code: the `DataverseValidationException` outcome (`Success` with `Info`, not `NotValid`), the image-name uniqueness rule, where early-bound classes are generated (`Logic`, not `Plugins`), the solution file name in `CONTRIBUTING.md`, a broken `VERSIONING.md` link, a misleading placeholder note and a duplicated section number.

### Solutions

- Exported `PillaroFramework` 1.0.0.3, managed and unmanaged. The Autonumbering table carried Czech strings in its English (1033) labels: the forms were named *Informace*, the `pl_Customer` field *Zákazník*, `pl_UseParentConfiguration` *Konfigurace brát z nadřazené*, the parent-child relationship *Podřízené konfigurace*, the two default lookup views *Všechny aktivní Autoumbering*, and all ten business rules on the table had a Czech name and the Czech placeholder description. 1033 is the only language the solution declares, so every English-speaking user saw them — including the certification reviewer, whom the AppSource functional document sends to that exact table. The *Autoumbering* typo went with them, including where it appeared in strings that were already English. Labels only; no schema, registration or behaviour change. The legacy `NavBarArea` titles are still Czech under language code 1029, which the Unified Interface does not render. 1.0.0.2 moved into the `Archive` folder; per-solution notes are in `power-platform-solutions/framework/changelog.md`.

### Marketplace

- The AppSource package creates the example configuration during install (#123). A managed solution carries tables but not their rows, so installing into a clean environment left the examples unusable: saving a Contact failed with *Key 'ForbiddenWords' value is null or empty* and creating a Task with *Primary autonumbering configuration does not exist for entity 'task'*. `PackageImportExtension.AfterPrimaryImport` now creates the two runtime settings and the primary autonumbering configuration, each only when missing.

### Security

- `System.Text.Json` 10.0.8 → 10.0.16 in the framework's `Plugins` project and both examples projects, with `System.IO.Pipelines` in the examples logic project, which 10.0.16 requires at the same version. 10.0.8 is affected by CVE-2026-128145 and CVE-2026-136570 (GHSA-jhxf-6qff-p2jg, GHSA-mr7c-36pq-2g89; high, denial of service), which every build reported as NU1903. The framework's plugin assembly merges the library, so the fix reaches an environment with the next export of the `PillaroFramework` and examples solutions.
- `src/Pillaro.Dataverse.PluginFramework.Plugins/Tools/ILMerge/PostBuildAction-single-project.txt` is now in the repository. The project copies it to the output, but `*.txt` in `.gitignore` kept it out, so the solution did not build from a fresh clone (MSB3030). Its twin in the framework project was already tracked.

### Repository

- Added `dynamics-365` and `csharp` to the repository's GitHub topics. 1.2.2 aligned the NuGet `PackageTags` across all four packages to include both, since neither term appeared in any of them and "Dynamics 365" is the most-searched term in this domain, but the repository's own GitHub topics were never updated to match.

## 1.2.2

### Pillaro.Dataverse.PluginFramework

- Autonumbering no longer resolves deactivated configurations (#88). Both the `GetAutoNumber` Custom API task and `AutoNumberingService` looked configurations up without any condition on `statecode`, so deactivating a `pl_autonumbering` record did not take it out of service. With a deactivated leftover beside a current configuration, the Custom API reported *More than one primary autonumbering configuration exists* even though only one was in use, and `AutoNumberingService` picked one of them at random: its query had no `Orders`, so `FirstOrDefault()` over `RetrieveMultiple` returned whichever row the platform happened to return first. Both now filter to active configurations, and `AutoNumberingService` orders its results so repeated calls resolve the same configuration, and reports more than one match as an error instead of choosing silently — the behaviour the Custom API task already had.

### Solutions

- Exported `PillaroFramework` 1.0.0.2 and `PillaroPluginFrameworkExamples` 1.0.0.1, managed and unmanaged. The framework solution carries the autonumbering fix above in its plugin assembly. The examples solution catches up with registrations that were added to the code after the last export: the `Post Delete Contact` step for `ArchiveDeletedContact`, `jobtitle` in the `Pre Update Contact` filter for `RecordJobTitleChange`, and a single Both image on `Post Update Task` in place of a separate pre-image and post-image. In both solutions the plugin assembly is registered under a new id, so an import replaces the previous assembly and plugin type registration rather than updating it in place. The previous versions moved into the `Archive` folders; per-solution notes are in `power-platform-solutions/framework/changelog.md` and `power-platform-solutions/examples/changelog.md`.

### Packaging

- Rewrote the NuGet `Description` of all four packages. nuget.org renders that field in search results and in `og:description`, not the package README, and every description still described how the package was built rather than the problem it solves. None of them contained "Dynamics 365" or the hyphenated "plug-in" spelling. Each description now opens with the problem domain, states what the artifact is, and ends with the license. The framework and testing descriptions live in the nuspec files, since those two packages are built with `nuget pack`.
- Aligned `PackageTags` across all four packages. The template advertised `vscode` and `templates`, the framework `dynamics crm`, and the CLI spelled Dynamics without a hyphen. All four now carry `dataverse`, `dynamics-365`, `power-platform`, `dataverse-plugin` and `csharp`, plus terms specific to each package. Package content is unchanged; only the search-facing metadata moved.

### Documentation

- Replaced the root README tagline. It omitted "Dataverse", the most-searched term in this domain, and led with "AI-ready standard", a claim the reader cannot verify from the page.
- Expanded the root README License section, which was a bare link. It now states that commercial use is free of charge, notes the Apache-2.0 patent grant and the NOTICE requirement, and links to the new `TRADEMARK.md`.
- The template package README now tells the reader to import the Pillaro framework solution into the Dataverse environment. `docs/plugins/getting-started.md` makes that a prerequisite for the runtime features — without it settings and logging do not work — but the step list went straight from build to deployment, so a reader who only ever sees the package README had no way to learn it. It is now step 4, ahead of the deployment step.
- Removed the commercial support paragraph from the root README `Overview`, where it sat as the second paragraph, before the reader knew what the framework does. The same offer, with the same link, already appears in `Support & Partnership` and again in `Need help?`.
- Added `TRADEMARK.md`, recording that the Apache-2.0 grant does not cover the names "Pillaro" and "Pillaro Dataverse Plugin Framework", what forks may and may not do with them, and where to send permission requests.


## 1.2.1

### Templates

- Fixed the Visual Studio Marketplace upload, which the Marketplace rejected with "Your extension type does not match the VSIX type. It should be uploaded as a Tools". The listing is registered with extension type `Templates` and that type cannot be changed after the extension is created, but the Marketplace only recognizes a package as a template extension when it carries nothing besides the templates. The VSIX shipped the listing logo, the `Overview.md` details asset and the license asset alongside the template, so it was classified as a tool. Those are now maintained in the publisher portal instead, and the VSIX ships only the project template: the manifest declares a single `Microsoft.VisualStudio.ProjectTemplate` asset, and `Icon`, `PreviewImage`, `License` and both `Microsoft.VisualStudio.Services.Content.*` assets are gone. This reverts the 1.2.0 changes that moved the listing overview and license into the package. `Test-VisualStudioVsix` now fails the build if any payload outside `ProjectTemplates/` reappears.
- Removed `Overview.md` from the Visual Studio packaging project. It was only there to be published as the details asset, which is exactly what the Marketplace rejects, and nothing referenced it any more.

## 1.2.0

First stable release since 1.1.2. It also carries the changes from 1.1.3-rc, which was never released as a stable version, so everything below reaches a 1.1.2 consumer for the first time.

### Pillaro.Dataverse.PluginFramework

- `TaskContext.AddEntityToUpdate(...)` is now actually written (#63). `PluginBase` applies the queued entities once all tasks of the execution have run: attributes queued for the same record by several tasks are merged and written with a single `Update`, so the registered steps are not triggered repeatedly, and in a pre-stage values for the record the plugin is running on are merged into the message target instead of being written separately. Nothing is written when a task fails. Writes are performed as the user the step runs as, so the audit keeps showing who changed the record; a task can ask for another one with `AddEntityToUpdate(entity, ServiceUser.Admin)` (`ServiceUser` mirrors `OrganizationServiceProvider`: `User`, `Admin`, `InitiatingUser`), in which case the record is written once per service user and never merged into the message target. The queue members are now documented, in the API and in `docs/plugins/task-model.md`.
- Fixed `TaskBase<TEntity>` so pre-images and post-images are initialized for every message (#61). They used to be loaded only for messages that also carry an `Entity` target (`Create`, `Update`), so a task registered on `Delete` got `null` in `PreImage` even though the image was registered on the step. `ContextEntity` initialization is unchanged.
- Added `GetPreImageName()` and `GetPostImageName()` to `TaskBase<TEntity>`, so a task whose step registers images under a name other than `image` can have them loaded into `PreImage` and `PostImage`.
- `HasPreImage(...)` and `HasPostImage(...)` validation now also fails when the image is registered on the step but carries no data, instead of reporting a valid step for an image the task would read as `null`.
- Entity-typed registration is now available for every message, not only `Update`. `OnCreate<TEntity>(...)`, `OnDelete<TEntity>(...)` and `OnMessage<TEntity>(...)` return an entity-typed builder, so typed filtering attributes (`WhenChanged(c => c.FirstName)`, `WithFilteringAttributes(c => c.FirstName)`) and typed images (`WithPreImage(..., c => c.FirstName)`) work for all of them. `WhenChanged(...)` is also available on the string-based builders.
- Added `WithBothImage(...)` and `PluginImageType.Both`, exposing the Dataverse `Both` image type (value 2) that the deployer could already write but no registration could produce.
- Added `WithImage(PluginImageOptions)` for the image combinations the shorthands cannot express: a distinct `EntityAlias` and an explicit `MessagePropertyName` (for example `Merge` with `SubordinateId`).
- Image `EntityAlias` is now registered from the registration instead of always being forced to the image name.
- Image `MessagePropertyName` derivation now handles `Send` per entity (`FaxId` for `fax`, `TemplateId` for `template`, otherwise `EmailId`), refining the derivation added in 1.1.3-rc. The derived value can also be overridden per image with `WithImage(PluginImageOptions)`.
- Fixed manifest validation, which rejected every image on a PreValidation step. Pre-images are valid in PreValidation, PreOperation and PostOperation; the rule that was missing is that post-images (and `Both`) are available only in PostOperation, and that is now enforced instead.
- Image uniqueness within a step is now checked per image collection using the entity alias, so a pre-image and a post-image may share a key while duplicates within one collection are rejected.
- The deployment diff now compares image `EntityAlias` and `MessagePropertyName`, so drift in either is detected.
- Cleaned up the README packed into the NuGet package: it no longer opens by explaining that it is included in the NuGet package. The `pillaro-dv` CLI bundled under `tools/Deployment` now carries `Company` and `Copyright` assembly metadata; its behavior is unchanged.
- Fixed step image registration so `MessagePropertyName` is derived from the step message instead of always sending `Target` (#57). Post-images on `Create` steps now register with `Id`; `SetState`/`SetStateDynamicEntity` use `EntityMoniker` and `Send`/`DeliverIncoming`/`DeliverPromote` use `EmailId`.
- Added support for Custom API MainOperation handlers in the deployment manifest (#56). A step registered with `OnMessage(...).MainOperation()` keeps the plugin type in the manifest so the assembly and plugin type are deployed, but no `SdkMessageProcessingStep` is created, updated, or deleted for it; the diff output marks it as `[TYPE-ONLY]`. Stage-30 steps auto-created by Dataverse for Custom APIs are never touched by step synchronization.
- Manifest validation now rejects MainOperation registrations that define images or target the platform messages `Create`, `Update`, or `Delete`.
- Deployment now re-enables steps that were manually disabled in Dataverse. A disabled step in the manifest is reported in the diff output (`State: step was disabled in Dataverse and will be re-enabled by deployment.`) and updated back to enabled, so deployed registrations always end up active.
- Deployment output now colors status labels: `CREATE` green, `UPDATE` yellow, `CHANGE`/`WARN` orange, `DELETE`/`ERROR` red, `TYPE-ONLY` cyan, and `OK` dimmed gray so changes stand out. Colors can be disabled with the standard `NO_COLOR` environment variable.

### Templates

- Rewrote the README packed into `Pillaro.Dataverse.PluginTemplate.DotNetNew` for first-time users. It was internal build documentation describing how the package is assembled from shared source and an overlay; it now covers the install and create commands, the generated solution structure, what the first build scaffolds into `Tools/`, the steps needed before a first deployment, and prerequisites. The packaging details moved to `docs/contributing/template-packaging.md`.
- Set `PackageProjectUrl` on the `dotnet new` template package. It was missing from the packed nuspec, so nuget.org showed no link to the repository.
- The Visual Studio Marketplace listing now states the Apache-2.0 license, through a `Microsoft.VisualStudio.Services.Content.License` asset. The manifest `<License>` element already pointed at the license text, but that is only shown in the Visual Studio install dialog, not on the listing.
- Fixed the VSIX `<Tags>` metadata. It was space-separated, and the Marketplace reads that element as a comma-separated list, so the extension carried the single tag `Dataverse Power Platform Dynamics 365 Plugin` and matched neither `dataverse` nor `plugin` in search.
- The Marketplace overview is now maintained in the repository as `Overview.md` and published through a `Microsoft.VisualStudio.Services.Content.Details` asset. Publishing replaces the overview text previously entered by hand in the publisher portal. `<MoreInfo>` now points at the repository instead of the company site.
- Removed the pre-relicensing "source-open" wording from the generated solution's `Logic/README.md`, which is shared template content and therefore shipped in both delivery formats.
- The framework version that generated projects reference is now stamped by the pipeline from a new `frameworkVersion` parameter, via `scripts/Set-TemplateFrameworkVersion.ps1`. It was a manual edit across six overlay csproj files, which is why released templates kept referencing an older framework than the one shipping alongside them. The parameter is required for `packageType: release`; the versions committed in the repository are now only a fallback for local builds. The references stay pinned rather than floating, because the `Plugins` project ILMerges the framework into the signed assembly that gets deployed, and a minor-version drift can change plugin behaviour in a working solution.
- Added links to the framework and testing NuGet packages to the `dotnet new` package README and the Marketplace overview.

### Documentation

- Corrected the root README tagline, which still called the project "source-open" after the 1.1.2 relicensing to the Apache License, Version 2.0, and added a license badge to the badge block.
- Added `docs/contributing/template-packaging.md`, covering the shared template source, the two delivery formats and how they differ, the shared-source staging that runs during pack, the VSIX build flow, and how the packaging projects are versioned.

### Examples

- Added two example tasks that cover the runtime behavior fixed in this release, with functional tests against a Dataverse environment: `ArchiveDeletedContact` records a deleted contact on its parent account (pre-image on a `Delete` step, written through the update queue) and `RecordJobTitleChange` queues a value in a pre-stage, where it is merged into the message target. Both need the examples solution to be deployed before the tests can pass.

## 1.2.0-rc

### Pillaro.Dataverse.PluginFramework

- `TaskContext.AddEntityToUpdate(...)` is now actually written (#63). `PluginBase` applies the queued entities once all tasks of the execution have run: attributes queued for the same record by several tasks are merged and written with a single `Update`, so the registered steps are not triggered repeatedly, and in a pre-stage values for the record the plugin is running on are merged into the message target instead of being written separately. Nothing is written when a task fails. Writes are performed as the user the step runs as, so the audit keeps showing who changed the record; a task can ask for another one with `AddEntityToUpdate(entity, ServiceUser.Admin)` (`ServiceUser` mirrors `OrganizationServiceProvider`: `User`, `Admin`, `InitiatingUser`), in which case the record is written once per service user and never merged into the message target. The queue members are now documented, in the API and in `docs/plugins/task-model.md`.
- Fixed `TaskBase<TEntity>` so pre-images and post-images are initialized for every message (#61). They used to be loaded only for messages that also carry an `Entity` target (`Create`, `Update`), so a task registered on `Delete` got `null` in `PreImage` even though the image was registered on the step. `ContextEntity` initialization is unchanged.
- Added `GetPreImageName()` and `GetPostImageName()` to `TaskBase<TEntity>`, so a task whose step registers images under a name other than `image` can have them loaded into `PreImage` and `PostImage`.
- `HasPreImage(...)` and `HasPostImage(...)` validation now also fails when the image is registered on the step but carries no data, instead of reporting a valid step for an image the task would read as `null`.
- Entity-typed registration is now available for every message, not only `Update`. `OnCreate<TEntity>(...)`, `OnDelete<TEntity>(...)` and `OnMessage<TEntity>(...)` return an entity-typed builder, so typed filtering attributes (`WhenChanged(c => c.FirstName)`, `WithFilteringAttributes(c => c.FirstName)`) and typed images (`WithPreImage(..., c => c.FirstName)`) work for all of them. `WhenChanged(...)` is also available on the string-based builders.
- Added `WithBothImage(...)` and `PluginImageType.Both`, exposing the Dataverse `Both` image type (value 2) that the deployer could already write but no registration could produce.
- Added `WithImage(PluginImageOptions)` for the image combinations the shorthands cannot express: a distinct `EntityAlias` and an explicit `MessagePropertyName` (for example `Merge` with `SubordinateId`).
- Image `EntityAlias` is now registered from the registration instead of always being forced to the image name.
- Image `MessagePropertyName` derivation now handles `Send` per entity (`FaxId` for `fax`, `TemplateId` for `template`, otherwise `EmailId`), refining the derivation added in 1.1.3-rc. The derived value can also be overridden per image with `WithImage(PluginImageOptions)`.
- Fixed manifest validation, which rejected every image on a PreValidation step. Pre-images are valid in PreValidation, PreOperation and PostOperation; the rule that was missing is that post-images (and `Both`) are available only in PostOperation, and that is now enforced instead.
- Image uniqueness within a step is now checked per image collection using the entity alias, so a pre-image and a post-image may share a key while duplicates within one collection are rejected.
- The deployment diff now compares image `EntityAlias` and `MessagePropertyName`, so drift in either is detected.
- Cleaned up the README packed into the NuGet package: it no longer opens by explaining that it is included in the NuGet package. The `pillaro-dv` CLI bundled under `tools/Deployment` now carries `Company` and `Copyright` assembly metadata; its behavior is unchanged.

### Templates

- Rewrote the README packed into `Pillaro.Dataverse.PluginTemplate.DotNetNew` for first-time users. It was internal build documentation describing how the package is assembled from shared source and an overlay; it now covers the install and create commands, the generated solution structure, what the first build scaffolds into `Tools/`, the steps needed before a first deployment, and prerequisites. The packaging details moved to `docs/contributing/template-packaging.md`.
- Set `PackageProjectUrl` on the `dotnet new` template package. It was missing from the packed nuspec, so nuget.org showed no link to the repository.
- The Visual Studio Marketplace listing now states the Apache-2.0 license, through a `Microsoft.VisualStudio.Services.Content.License` asset. The manifest `<License>` element already pointed at the license text, but that is only shown in the Visual Studio install dialog, not on the listing.
- Fixed the VSIX `<Tags>` metadata. It was space-separated, and the Marketplace reads that element as a comma-separated list, so the extension carried the single tag `Dataverse Power Platform Dynamics 365 Plugin` and matched neither `dataverse` nor `plugin` in search.
- The Marketplace overview is now maintained in the repository as `Overview.md` and published through a `Microsoft.VisualStudio.Services.Content.Details` asset. Publishing replaces the overview text previously entered by hand in the publisher portal. `<MoreInfo>` now points at the repository instead of the company site.
- Removed the pre-relicensing "source-open" wording from the generated solution's `Logic/README.md`, which is shared template content and therefore shipped in both delivery formats.
- The framework version that generated projects reference is now stamped by the pipeline from a new `frameworkVersion` parameter, via `scripts/Set-TemplateFrameworkVersion.ps1`. It was a manual edit across six overlay csproj files, which is why released templates kept referencing an older framework than the one shipping alongside them. The parameter is required for `packageType: release`; the versions committed in the repository are now only a fallback for local builds. The references stay pinned rather than floating, because the `Plugins` project ILMerges the framework into the signed assembly that gets deployed, and a minor-version drift can change plugin behaviour in a working solution.
- Added links to the framework and testing NuGet packages to the `dotnet new` package README and the Marketplace overview.

### Documentation

- Corrected the root README tagline, which still called the project "source-open" after the 1.1.2 relicensing to the Apache License, Version 2.0, and added a license badge to the badge block.
- Added `docs/contributing/template-packaging.md`, covering the shared template source, the two delivery formats and how they differ, the shared-source staging that runs during pack, the VSIX build flow, and how the packaging projects are versioned.

### Examples

- Added two example tasks that cover the runtime behavior fixed in this release, with functional tests against a Dataverse environment: `ArchiveDeletedContact` records a deleted contact on its parent account (pre-image on a `Delete` step, written through the update queue) and `RecordJobTitleChange` queues a value in a pre-stage, where it is merged into the message target. Both need the examples solution to be deployed before the tests can pass.

## 1.1.3-rc

### Pillaro.Dataverse.PluginFramework

- Fixed step image registration so `MessagePropertyName` is derived from the step message instead of always sending `Target` (#57). Post-images on `Create` steps now register with `Id`; `SetState`/`SetStateDynamicEntity` use `EntityMoniker` and `Send`/`DeliverIncoming`/`DeliverPromote` use `EmailId`.
- Added support for Custom API MainOperation handlers in the deployment manifest (#56). A step registered with `OnMessage(...).MainOperation()` keeps the plugin type in the manifest so the assembly and plugin type are deployed, but no `SdkMessageProcessingStep` is created, updated, or deleted for it; the diff output marks it as `[TYPE-ONLY]`. Stage-30 steps auto-created by Dataverse for Custom APIs are never touched by step synchronization.
- Manifest validation now rejects MainOperation registrations that define images or target the platform messages `Create`, `Update`, or `Delete`.
- Deployment now re-enables steps that were manually disabled in Dataverse. A disabled step in the manifest is reported in the diff output (`State: step was disabled in Dataverse and will be re-enabled by deployment.`) and updated back to enabled, so deployed registrations always end up active.
- Deployment output now colors status labels: `CREATE` green, `UPDATE` yellow, `CHANGE`/`WARN` orange, `DELETE`/`ERROR` red, `TYPE-ONLY` cyan, and `OK` dimmed gray so changes stand out. Colors can be disabled with the standard `NO_COLOR` environment variable.

## 1.1.2

### Pillaro.Dataverse.PluginFramework

- Relicensed from the Pillaro Community License (PCL) v1.0 to the Apache License, Version 2.0. NuGet package metadata now uses the `Apache-2.0` SPDX license expression, and a `NOTICE` file was added to the repository.

### Pillaro.Dataverse.PluginFramework.Testing

- Relicensed from the Pillaro Community License (PCL) v1.0 to the Apache License, Version 2.0. NuGet package metadata now uses the `Apache-2.0` SPDX license expression.

### Templates

- Relicensed the template license file (`dotnet new` package and Visual Studio VSIX) to the Apache License, Version 2.0.
- Updated generated projects to reference `Pillaro.Dataverse.PluginFramework` and `Pillaro.Dataverse.PluginFramework.Testing` version `1.1.2`.

## 1.1.1

### Pillaro.Dataverse.PluginFramework

- Fixed generated Windows deployment wrappers when NuGet package or project paths contain diacritics or other non-ASCII characters.
- Improved the local NuGet package build helper so it resolves repository paths correctly when run from the `scripts` directory and keeps the downloaded NuGet CLI outside the repository.

### Pillaro.Dataverse.PluginFramework.Testing

- Added Windows deployment scaffolding coverage for Unicode paths, profile forwarding, settings resolution, working directory handling, and exit code propagation.

## 1.1.1-rc

### Pillaro.Dataverse.PluginFramework

- Fixed generated Windows deployment wrappers when NuGet package or project paths contain diacritics or other non-ASCII characters.
- Improved the local NuGet package build helper so it resolves repository paths correctly when run from the `scripts` directory and keeps the downloaded NuGet CLI outside the repository.

### Pillaro.Dataverse.PluginFramework.Testing

- Added Windows deployment scaffolding coverage for Unicode paths, profile forwarding, settings resolution, working directory handling, and exit code propagation.

## 1.1.0

### Pillaro.Dataverse.PluginFramework

- Added code-first plugin registration metadata API through `Register(IPluginRegistration registration)`.
- Added deployment CLI support for Dataverse plugin assembly deployment and plugin step/image synchronization.
- Added generated deployment tooling for consuming plugin projects.
- Added generated early-bound entity generation tooling.
- Added Visual Studio VSIX project template support for generating a standard Logic / Plugins / Tests solution structure.
- Fixed deployment registration upsert so image create/update changes are applied even when the parent step is unchanged.
- Changed `SecureConfig` and `UnsecureConfig` handling to expose raw string values intentionally instead of automatic JSON parsing.
- Improved logging for plugin registration, configuration, and empty registration metadata.
- Updated documentation for plugin registration, deployment, early-bound generation, CI/CD, generated tooling, and Visual Studio template packaging.

### Pillaro.Dataverse.PluginFramework.Testing

- Aligned package dependencies and metadata for configuration, environment variables, memory cache, and Dataverse testing support.
- Added support required by generated template test projects.

## 1.1.0-rc

### Pillaro.Dataverse.PluginFramework

- Added code-first plugin registration metadata API through `Register(IPluginRegistration registration)`. See [Plugin Registration API](docs/plugins/plugin-registration-api.md).
- Added deployment CLI support for Dataverse plugin assembly deployment and plugin step/image synchronization. See [Deployment Plugins](docs/plugins/deployment-plugins.md).
- Added generated deployment tooling for consuming plugin projects, including `PillaroSettings.json`, deployment wrappers, and deployment documentation.
- Added generated early-bound entity generation tooling for consuming plugin projects, including `Tools/EarlyBound/GenerateEarlyBound.bat`, user-owned `Tools/EarlyBound/EarlyBoundSettings.json`, package-managed tooling documentation, and Power Platform CLI (`pac modelbuilder`) support. See [Early-Bound Entity Generation](docs/plugins/early-bound-generation.md).
- Fixed deployment registration upsert so image create/update changes are applied even when the parent step is unchanged.
- Changed `SecureConfig` and `UnsecureConfig` handling to expose raw string values intentionally instead of automatic JSON parsing.
- Added unsecure configuration details to logs and masked secure configuration values by logging only that secure configuration is registered.
- Added logging when `Register` method is empty or not overridden, indicating no steps were registered via registration API.
- Clarified documentation for Create and Update filtering attributes, generated deployment tooling, SDK-style early-bound source inclusion, and `MinimalSeverityLevel`.
- Aligned package dependency metadata and deployment documentation with the current build and packaging behavior.
- Fixed issue #25, where the NuGet package build had incorrect changelog content.

### Pillaro.Dataverse.PluginFramework.Testing

- Aligned package dependencies and package metadata for configuration, environment variable, memory cache, and Dataverse testing support.
- Fixed issue #25, where the NuGet package build had incorrect changelog content.

### 1.0.2

### Pillaro.Dataverse.PluginFramework
- Promoted package version after successful verification and production deployment.
- No functional changes were introduced in this release.

### Pillaro.Dataverse.PluginFramework.Testing
- Promoted package version after successful verification and production deployment.
- No functional changes were introduced in this release.


### 1.0.2-rc

### Pillaro.Dataverse.PluginFramework
- Improved release readiness before the production version.
- Added CI/CD documentation for testing, packaging, and release workflow.
- Updated contributing guidelines with branching strategy and pull request rules.
- Added documentation for the model-driven Pillaro Plugin Framework application.
- Documented recommended C# language version setup for plugin projects.

### Pillaro.Dataverse.PluginFramework.Testing
- Added nightly automated testing against a live Dataverse environment.
- Added test execution to the package build pipeline.
- Added publishing of test results and code coverage.
- Updated testing documentation with continuous testing information.

## 1.0.1-rc

### Pillaro.Dataverse.PluginFramework
- Release candidate for the next framework release.
- Core plugin documentation has been completed and aligned with the current framework structure.
- Framework behavior is being validated before final release.

### Pillaro.Dataverse.PluginFramework.Testing
- Release candidate for the next testing package release.
- Core testing documentation structure has been prepared and aligned with the current testing architecture.
- Testing behavior is being validated before final release.

## 1.0.1-ci

### Pillaro.Dataverse.PluginFramework
- Finalizing framework logic and validating it before production release.
- Ongoing testing of the stabilized API.
- Documentation is being completed and refined for the final release.
- Provides a structured, task-based foundation for Microsoft Dataverse plugins.

### Pillaro.Dataverse.PluginFramework.Testing
- Finalizing testing layer logic and validating real-world scenarios.
- Ongoing testing of integration with the core framework.
- Documentation is being completed and refined for the final release.
- Enables effective testing of plugins built on top of the framework.

## 1.0.0-ci

### Pillaro.Dataverse.PluginFramework
- Continuous integration build of the core plugin framework.
- Intended for internal testing and validation only.
- May contain incomplete or unstable changes.

### Pillaro.Dataverse.PluginFramework.Testing
- Continuous integration build of the testing package.
- Intended for internal testing of plugin scenarios.
- May contain incomplete or unstable changes.
