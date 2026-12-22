---
name: pillaro-implement
description: "Step 3 of 3 in the Pillaro Dataverse Plugin Framework workflow. Use when a task from an approved plan has its tests and now needs the implementation and plugin registration, followed by a clean build and the offline registration check. Takes one task at a time."
argument-hint: "Name of the approved task from the plan"
---

<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Step 3 — Implement the task and its registration

Implement **one task from the approved plan** so that its tests from step 2 pass after deployment.

Rules: [`tasks.instructions.md`](../../../.github/instructions/pillaro-tasks.instructions.md),
[`plugins.instructions.md`](../../../.github/instructions/pillaro-plugins.instructions.md),
[`build-quality.instructions.md`](../../../.github/instructions/pillaro-build-quality.instructions.md). Paths
and the reference files: [`project-setup.md`](../../../.pillaro/project-setup.md).

## Before you write code

Check that every entity the task uses has an early-bound type:

1. The entity is listed in `entityNamesFilter` in `EarlyBoundSettingsFile`.
2. `EarlyBoundEntityFile` for it exists in **this** `Logic` project, with the attributes the task
   needs. Another project's early-bound files do not count.

If either is missing, stop and tell the developer which entity and attributes to add to
`EarlyBoundSettings.json`; they add it and run `EarlyBoundGenerator`, not you — not even after the plan is
approved. Never edit `EarlyBound/` or `EarlyBoundSettings.json`, and never write late-bound code to get
around it (PF-DATA-005–007).

## What to do

1. **Task** — replace the stub from step 2 in `Tasks/<Entity>/<TaskName>.cs`:
   - `AddValidations()` from the contract's `trigger` and `preconditions` — when the task runs,
   - `DoExecute()` from `rules` and `dataAccess` — what it does, including the rejection with
     `DataverseValidationException` when a rule is broken,
   - supporting logic in `Features/<FeatureName>/` only when it is large or shared.
2. **Plugin** — in the plugin named by the plan:
   - add `RegisterTask<TaskName>(...)` at the position the plan gives (after the tasks it depends on),
   - in `Register(...)`, extend the existing step or add the new one exactly as the plan says. A new
     step or image needs a GUID from the developer — ask, never invent one (PF-REG-002/003).
3. **Project file** — add every new file to the `Logic` project file (PF-BUILD-007).
4. **Fast loop** from [`verify.md`](../../../.pillaro/ai/verify.md): build `Logic`, `Plugins` and the
   test project with zero warnings, then `manifest` from the freshly built `Plugins` DLL and
   `validate`. A non-zero exit code after any command is a stop — fix and repeat. If `validate` fails
   only because a GUID is still an all-zero placeholder, stop and report which step or image needs
   one.
5. **Compare the manifest with the plan.** `validate` checks that the registration is well formed,
   not that it is the one approved: for every step in the plan's `registration:` block, find it in the
   manifest with the same entity, message, stage and mode, the planned filtering attributes and
   images, and the task registered in the planned order — one step per message the task's
   `RegisterTask<T>(...)` lists (PF-REG-001). Report every difference.
6. **Hand over.** Deployment is done by a person (PF-PROC-005). After it, the task's tests and the
   tests of every task in `sharesStepWith` are run against the dev environment.

## Report

- Files changed, and what the plan said for each.
- The build, `manifest` and `validate` results, and the manifest-to-plan comparison. If the CLI has only `deploy`, say that `manifest` and
  `validate` were skipped.
- GUIDs still to be supplied, and anything that deviates from the plan, with the reason.

## Never

- Change the tests from step 2 to fit the implementation (PF-ENV-007). If a test is wrong, say so
  and ask.
- Run `deploy`, or change registration beyond what the plan says.
- Fill a gap the approval left open with your own rule. An open question approved without an answer
  is implemented in the narrowest literal reading of the requirement — no added limits, lengths,
  formats or triggers — and the choice is named in the report.
- Switch from `DataServiceProvider` to `OrganizationServiceProvider`, or to another data context,
  without the plan saying so (PF-DATA-001/002).
