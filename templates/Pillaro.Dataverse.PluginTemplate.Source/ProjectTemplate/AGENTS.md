<!-- pillaro:begin — managed by pillaro-dv ai-sync: this block is replaced on every sync; write your own content outside it -->
# AI instructions — Pillaro Dataverse Plugin Framework

This solution is built on the Pillaro Dataverse Plugin Framework. These instructions apply to every
AI coding agent working in it — Claude Code, GitHub Copilot and Codex read the same rules.

Rules have stable IDs (`PF-XXX-NNN`); reference them in commits, reviews and plans. The rule files
are in [`rules/`](.pillaro/ai/rules/). Read the rule file for the area you are touching before you
write code there. Paths and reference files of this solution: [`project-setup.md`](.pillaro/project-setup.md).

## Hard boundaries — read first

No task justifies breaking these.

1. **PF-ARCH-001/002** — business logic lives in the `Logic` project (tasks and features). Plugin
   classes only register tasks; the `Plugins` project is the deployment shell.
2. **PF-DATA-005/006/007** — never write or edit files under `EarlyBound/`; `pac modelbuilder`
   generates them. A missing type or attribute is generated against the dev environment after the plan
   is approved — never a hand-written partial class, never a late-bound workaround.
3. **PF-REG-002/003** — a new step or image ID is the output of `New-Guid`. Never write one yourself,
   and never copy one from documentation or another solution.
4. **PF-ERR-001** — an expected business rejection is `DataverseValidationException` (or
   `ThrowWithWarning(...)`): the task ends `Success` with `Info` in the log. Never
   `InvalidPluginExecutionException` or `ThrowWithError(...)`, which end as `Error` in monitoring.
5. **PF-PROC-004/005** — never commit a connection string, a secret or `key.snk` content. Deploy
   only to the dev environment the team named in `expectedEnvironmentUrl`, and only with
   `--require-expected-environment`. Never to test, UAT or production: the team's pipeline does that.
6. **PF-ENV-\*** — integration tests run only when you are told to (running `dataverse-plugin-build` on
   an approved plan is that), and only against a dedicated dev environment — never test, UAT or
   production.
7. **PF-TEST-001** — tests run against real Dataverse. Never mock `IOrganizationService` or
   Dataverse behavior.

## Rule catalog

| File | Covers |
|---|---|
| [`00-architecture.md`](.pillaro/ai/rules/00-architecture.md) | Where code lives: `Logic` vs `Plugins`, folder layout |
| [`10-plugin.md`](.pillaro/ai/rules/10-plugin.md) | Plugin classes, constructor, `Register(...)` |
| [`20-task.md`](.pillaro/ai/rules/20-task.md) | Tasks: one responsibility, `AddValidations` vs `DoExecute` |
| [`30-validation.md`](.pillaro/ai/rules/30-validation.md) | The validation chain |
| [`40-data-access.md`](.pillaro/ai/rules/40-data-access.md) | Data providers, execution context, attribute names, early-bound |
| [`50-logging-errors.md`](.pillaro/ai/rules/50-logging-errors.md) | Logging and the `DataverseValidationException` contract |
| [`60-registration.md`](.pillaro/ai/rules/60-registration.md) | Steps, images, GUIDs, step naming |
| [`70-testing.md`](.pillaro/ai/rules/70-testing.md) | Integration tests, test data, naming, running them |
| [`80-build-quality.md`](.pillaro/ai/rules/80-build-quality.md) | Zero-warning build, forbidden patterns |
| [`90-process-security.md`](.pillaro/ai/rules/90-process-security.md) | Secrets, deployment, changelog |

## Workflow: requirement → plan → working plugin on dev

One requirement maps to one task file. A consultant who does not write C# can drive this; the full
method, the intake format and worked examples are in
[`analysis-workflow.md`](.pillaro/ai/analysis-workflow.md). The person approves the plan; everything
after that runs without stopping between tasks:

| Step | Skill | Result |
|---|---|---|
| 1 | `dataverse-plugin-plan` | plan: plugins, tasks, steps, tests, open questions — no code |
| 2 | `dataverse-plugin-build` | for every approved task: tests first, the task and its registration, a clean build, deployment to dev, passing tests — together with the tests of every task sharing its step |

In Claude Code and GitHub Copilot the skills run as `/dataverse-plugin-plan` etc.; in Codex as
`$dataverse-plugin-plan`. Every tool also picks them up from a plain request such as "plan these
requirements".

## Fast loop — run it yourself after every change

Exact commands: [`verify.md`](.pillaro/ai/verify.md).

```text
1. dotnet build Logic, Plugins and Tests -c Release       # zero warnings (PF-BUILD-001), stop on a non-zero exit code
2. dotnet <cliDll> manifest --assembly <the Plugins DLL just built> --output artifacts/plugin-manifest.json
3. dotnet <cliDll> validate --manifest artifacts/plugin-manifest.json
4. compare the manifest with the plan: every planned step, image and filter, nothing else
```

`<cliDll>` is the CLI bundled in the framework package; its path is the `$cliDll` line of
`Plugins/Tools/Deployment/DeployPlugins.ps1`. A non-zero exit code is a hard stop. If
`dotnet <cliDll> --help` lists only `deploy`, skip steps 2–3 and say so — never install another CLI.

The fast loop cannot catch a merged `Plugins` DLL without `ProxyTypesAssemblyAttribute`
(PF-BUILD-006): it builds and validates, then every early-bound call fails in Dataverse with "not a
known entity type". If you see that message, fix the assembly — never rewrite the task to late-bound.

## The framework version decides what you may use

Read the package versions before relying on a feature: `Pillaro.Dataverse.PluginFramework` in the
`Logic` project and `Pillaro.Dataverse.PluginFramework.Testing` in the test project. They are separate
packages and a partial upgrade leaves them different:

| Feature | Needs |
|---|---|
| Update queue `TaskContext.AddEntityToUpdate(...)` (PF-DATA-010), `WithBothImage(...)`, `ServiceUser` | 1.2.0 — on older versions the queue is never written; update the target directly instead |
| CLI `manifest` / `validate`; early-bound namespace default without `.EarlyBound`; these AI instructions | 1.3.0, release candidates included |
| `deploy --require-expected-environment` (PF-PROC-005) | 1.3.0, from `1.3.0-rc.5`. An older CLI refuses the option with exit code 2: do not deploy, report it |
| `ExpectedEnvironmentUrl` check in the test fixture (PF-ENV-006) | `Pillaro.Dataverse.PluginFramework.Testing` in the **test project** — a separate package from the framework — 1.3.0, release candidates included. With an older one the setting is ignored: no integration tests, only the offline build |

A project created from the Visual Studio template 1.0.3 or older has a doubled `Logic` in its
namespaces (`Contoso.Crm.Logic.Logic.Plugins`), where `Logic.Contact.Fields.X` fails with CS0234. Tell
the developer to replace `.Logic.Logic` with `.Logic`; do not work around it with other names or strings.

If a feature the work needs is missing, say so in the plan — never assume it silently works.

## Integration tests against a live environment

Only with a connection to a **dedicated dev environment**:

- Read [`70-testing.md`](.pillaro/ai/rules/70-testing.md) and its `PF-ENV-*` rules first.
- Check that the test project's `Pillaro.Dataverse.PluginFramework.Testing` implements PF-ENV-006 (table
  above) and that the test settings set `ExpectedEnvironmentUrl`; the fixture then refuses any other
  environment. Never bypass that check.
- A failing test is fixed by fixing the task, or reported to a person — never by editing the test.
- Deploying there: `PF-PROC-005` in [`90-process-security.md`](.pillaro/ai/rules/90-process-security.md),
  exact command in [`verify.md`](.pillaro/ai/verify.md). The connection string is never printed.
<!-- pillaro:end -->

## Rules of this solution

Your team's own rules go here, outside the managed block — `ai-sync` keeps them.
