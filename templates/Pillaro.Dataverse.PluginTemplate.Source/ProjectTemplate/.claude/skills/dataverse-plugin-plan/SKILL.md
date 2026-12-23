---
name: dataverse-plugin-plan
description: "Use when someone brings business requirements for Dataverse / Dynamics 365 plugins — a consultant's analysis, a ticket, a change request — and wants them turned into a reviewable plan of plugins, tasks, plug-in steps and tests. Writes no code. After the plan is approved, dataverse-plugin-build does the rest."
argument-hint: "Paste the requirements, or the path to a file with them"
---

<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Plan Dataverse plugins

Turn business requirements written in plain language into a plan a consultant can review without
reading C#. **Write no code in this step.** The plan is the one checkpoint a person has to
pass: after it is approved, `dataverse-plugin-build` writes the tests and the code, deploys to dev and
runs the tests on its own. So everything a person must decide belongs in the plan.

Follow [`analysis-workflow.md`](../../../.pillaro/ai/analysis-workflow.md) sections 1–3 and use its
formats. Paths and names of this solution: [`project-setup.md`](../../../.pillaro/project-setup.md). The rules
are indexed in [`AGENTS.md`](../../../AGENTS.md).

## What to do

1. **Restate each requirement** in the intake shape of `analysis-workflow.md` §1 (`requirement`,
   `entity`, `trigger`, `rule`, `outcome`). If something the plan needs is not stated — the trigger,
   a value, the rejection text — ask. Never invent it.
2. **Check the framework versions** against the version table in `AGENTS.md`:
   `Pillaro.Dataverse.PluginFramework` in the `Logic` project and `Pillaro.Dataverse.PluginFramework.Testing`
   in the test project — they are separate packages and can differ. A feature the plan needs but the
   version does not have goes into the plan as a finding.
3. **Plugin breakdown** (§2): group the requirements by entity or capability. Look in `Plugins/` of
   the `Logic` project for an existing `<Entity>Plugin` first — usually the plan extends it.
4. **Find the step for each task**: entity × message × stage × mode. Read the plugin's `Register(...)`
   to see whether that step exists. If it does, the task joins it: list the filtering attributes and
   image columns it adds and the tasks already on it (PF-REG-010), and keep their order — a task that
   reads a value runs after the task that sets it (PF-REG-011). Create and Update are separate steps:
   list each with its own neighbours, filters and images. Plan no filter on a Create
   step: it runs on every Create, whatever its filter. A new rejection can also break tests of tasks on other steps: list every
   existing test that sends the same message to the same entity, at any stage, whose data the new rule
   would reject, and put the data change — or the conflict between the requirements — in the plan.
   Find them by searching the entity's test folder for every attribute the new rule checks — each
   place a test sets it to `null` or empty, or leaves it out of a Create — not from memory.
5. **Tell "submitted" from "changed".** A filtering attribute and `EntityWithAtLeastOneAttribute` only
   say the column is in the request; it may carry the same value as before. When the requirement says
   "changes", plan a pre-image with that column on Update, a precondition that compares the two
   values, and a test that resubmits the same value (PF-TASK-009). If the requirement does not say what
   happens when the value is cleared, ask.
6. **Check the early-bound types** the tasks need: each entity listed in `EarlyBoundSettings.json`,
   its class and the needed attributes present in the `Logic` project. List what is missing as "to
   generate", with the entry to add; the build step generates it after approval (PF-DATA-007). Change
   nothing now.
7. **Task breakdown** (§3): one task per requirement, split when a requirement bundles two unrelated
   rules. Write the YAML contract for each task, including `registration:`, `sharesStepWith:` and
   `tests:` — the happy path, one test per rejection with its exact message, and the skip or no-change
   cases the preconditions define (PF-TEST-005). Name tasks by the verb vocabulary in
   [`20-task.md`](../../../.pillaro/ai/rules/20-task.md#naming-vocabulary-pf-task-007).
8. **Check what the build step will need**, reading only: `expectedEnvironmentUrl` in the `Plugins`
   project's `PillaroSettings.json` and `ExpectedEnvironmentUrl` in the test settings name the same dev
   environment, and `solution` is a real solution name. What is missing goes into the questions — the
   owner's initials for new test classes too — so the build does not stop to ask later. Never open a file or variable that holds the
   connection string.
9. **Stop and present the plan.** Wait for approval or changes; fold changes in and present it again.

## Output

For each requirement, the block from "What the plan looks like when it is done" in
`analysis-workflow.md`:

```text
R3 — Normalize the customer's phone number
  Plugin:      ContactPlugin (existing)                      — extend
  Task:        SetNormalizedPhoneNumber (new)                 Tasks/Contact/SetNormalizedPhoneNumber.cs
  Step:        contact Create PreOperation Synchronous        existing; no image (filters do not apply to Create)
                 order: SetMandatoryFields → SetNormalizedPhoneNumber → CheckDuplicity
  Step:        contact Update PreOperation Synchronous        existing; + filter telephone1; no image
                 order: SetNormalizedPhoneNumber → CheckDuplicity → RestrictStatusChange
  Hand-over:   assigns ContextEntity.Telephone1, so CheckDuplicity compares the normalized number
  Rejects:     —
  Tests:       Tests/Contact/SetNormalizedPhoneNumberTests.cs
               CreateContact_WithLocalNumber_StoresInternationalFormat         success
               UpdateContact_ChangingPhone_RenormalizesNumber                  success
               UpdateContact_WithoutPhone_LeavesPhoneUnchanged                 success, no change
               + re-run after deploy: CheckDuplicityTests (both steps), SetMandatoryFieldsTests
                 (Create), RestrictStatusChangeTests (Update)
```

No image is needed here because normalizing a resubmitted number gives the same number. A value
handed to a later task on the same step is assigned to `ContextEntity`; a value queued with
`AddEntityToUpdate` reaches the target only after all tasks have run (PF-DATA-010).

Then the YAML contract of each task, then a list of open questions and findings — each open question
ends with "Recommended: …" — one answer, and how it would change the tests. The recommendation is the
narrowest reading of the requirement: it never adds a trigger, a message, a write, a record or a rule
the requirement does not state. A message the requirement does not name (Create, when it says
"changes") is not in the plan; ask about it, recommended "not included". The list covers missing values,
early-bound types to generate, framework version gaps, missing dev environment settings.

## Never

- Invent a business rule, a value, a trigger or a rejection message. A rejection message is copied
  verbatim, in the users' language (PF-ERR-004).
- Put a step or image GUID in the plan. The build step generates them (PF-REG-003).
- Skip the review and continue to tests or code "to save a round trip".
- Overwrite the plan the reviewer approved. Record the approval's decisions below it, so the reviewed
  version stays readable.

Next step, after the plan is approved: `dataverse-plugin-build`.
