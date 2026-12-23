<!-- pillaro:begin — managed by pillaro-dv ai-sync: this block is replaced on every sync; write your own content outside it -->
# GitHub Copilot instructions — Pillaro Dataverse Plugin Framework

This solution follows [`AGENTS.md`](../AGENTS.md): the hard boundaries, the workflow and the rule
catalog. The files below apply the same rules in Copilot's format; if one ever disagrees with the
rule files, the rule files win.

## Hard boundaries

No request justifies breaking these. Details and reasons: [`AGENTS.md`](../AGENTS.md).

1. Business logic lives in `Logic` (tasks and features). Plugin classes only register tasks.
2. Never write or edit files under `EarlyBound/`. A missing entity or attribute is generated
   with `pac modelbuilder` after the plan is approved — no hand-written partial class, no late-bound
   workaround.
3. A new step or image ID is the output of `New-Guid`. Never write one yourself, and
   never copy one from documentation or another solution.
4. An expected business rejection is `DataverseValidationException` or `ThrowWithWarning(...)` —
   never `ThrowWithError(...)` or `InvalidPluginExecutionException`, which end as `Error`.
5. Never commit a connection string, a secret or `key.snk` content. Deploy only to
   the dev environment named in `expectedEnvironmentUrl`, with `--require-expected-environment`.
6. Integration tests run only when you are told to, and only against a dedicated dev environment.
7. Tests run against real Dataverse. Never mock `IOrganizationService`.

## How to work: plan → working plugin on dev

A requirement becomes a working plugin in two steps. Each is a skill — type `/` in chat. A person
reviews the plan; after that the build runs to the end without stopping between tasks.

| Step | Skill | Input | Result |
|---|---|---|---|
| 1 | `/dataverse-plugin-plan` | requirements in plain language | plan: plugins, tasks, steps, tests — no code |
| 2 | `/dataverse-plugin-build` | the approved plan | tests first, tasks, registration, clean build, deployment to dev, passing tests |

The full method, with the intake format and worked examples:
[`analysis-workflow.md`](../.pillaro/ai/analysis-workflow.md).

## Instructions Copilot applies automatically

| File | Applies to | Rules |
|---|---|---|
| [`plugins`](instructions/dataverse-plugin-plugins.instructions.md) | `Plugins/` of the Logic project | [10-plugin](../.pillaro/ai/rules/10-plugin.md), [60-registration](../.pillaro/ai/rules/60-registration.md) |
| [`tasks`](instructions/dataverse-plugin-tasks.instructions.md) | `Tasks/` and `Features/` of the Logic project | [20-task](../.pillaro/ai/rules/20-task.md), [30-validation](../.pillaro/ai/rules/30-validation.md), [40-data-access](../.pillaro/ai/rules/40-data-access.md), [50-logging-errors](../.pillaro/ai/rules/50-logging-errors.md) |
| [`tests`](instructions/dataverse-plugin-tests.instructions.md) | the test project | [70-testing](../.pillaro/ai/rules/70-testing.md) |
| [`build-quality`](instructions/dataverse-plugin-build-quality.instructions.md) | all C# code | [80-build-quality](../.pillaro/ai/rules/80-build-quality.md) |

Project paths, namespaces and the reference files: [`project-setup.md`](../.pillaro/project-setup.md).

Before relying on a framework feature, check the version table in
[`AGENTS.md`](../AGENTS.md#the-framework-version-decides-what-you-may-use).
<!-- pillaro:end -->
