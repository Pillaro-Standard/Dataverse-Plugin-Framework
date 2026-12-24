---
name: dataverse-plugin-build
description: "Use when a plan of Dataverse / Dynamics 365 plugins from dataverse-plugin-plan has been approved and should be carried out: writes the integration tests first, then the tasks and their registration, checks the build, deploys to the dev environment and runs the tests there. Works through all approved tasks without stopping between them."
argument-hint: "Nothing for the whole approved plan, or the names of the tasks to build"
---

<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Build an approved plan

Carry out the approved plan from start to finish: tests → implementation → offline checks → deployment
to dev → tests pass. Take **all approved tasks** unless the user names some. Do not stop between
tasks or steps to ask for a go-ahead: the approved plan is the go-ahead. Stop only for a reason listed
under [When to stop](#when-to-stop).

No approved plan in the conversation or in a file? Run `dataverse-plugin-plan` first.

Rules: [`tests.instructions.md`](../../../.github/instructions/dataverse-plugin-tests.instructions.md),
[`tasks.instructions.md`](../../../.github/instructions/dataverse-plugin-tasks.instructions.md),
[`plugins.instructions.md`](../../../.github/instructions/dataverse-plugin-plugins.instructions.md),
[`build-quality.instructions.md`](../../../.github/instructions/dataverse-plugin-build-quality.instructions.md). Exact
commands: [`verify.md`](../../../.pillaro/ai/verify.md). Paths and the reference files:
[`project-setup.md`](../../../.pillaro/project-setup.md).

## 1. Prepare

1. **Dev environment.** Two settings name it, both committed and neither secret:
   `profiles.<profile>.expectedEnvironmentUrl` in the `Plugins` project's `PillaroSettings.json` (normally
   the `debug` profile) and `ExpectedEnvironmentUrl` in the test project's `appsettings.json`. If only
   one is set, copy its value to the other. If neither is, ask the user for the URL of the dev
   environment and write it to both. Never take the URL from the connection string: it is what the
   connection is checked against.
2. **Early-bound types.** For every type or attribute the plan lists as missing, add the entity to
   `entityNamesFilter` in `EarlyBoundSettingsFile` and run the generator with the command from
   `verify.md`, which names the dev environment explicitly. Then check that the types exist and what
   else changed in `EarlyBound/`. Never write or edit a file there yourself, and never use late-bound
   code instead (PF-DATA-005–007).

If the user wants no deployment, or the environment is not available, still do steps 2–4 and say in
the report what was not verified.

## 2. Tests first

For each task, write its tests before its logic. They come from the approved plan, so they check the
requirement, not the code.

1. Each entry of the task's `tests:` list becomes one test method with exactly that name, in
   `Tests/<Entity>/<TaskName>Tests.cs`: the happy path, one test per rejection asserting its exact
   message, and the skip or no-change cases (PF-TEST-005). Where the approval settled a case the plan left
   open, the name states the decided outcome (`…_KeepsAccountEmail`, not `…_HandlesClearedValue`).
2. Use the entity's repository for test data. If its default record would fail the new task, or any
   other task on the same step, fix the default record in the repository, not in the test. If an
   existing test of another task sends data the new rule rejects, give that test the data the rule
   needs without changing what it asserts — the plan lists these tests. That is adapting test data to
   an approved rule, not weakening a test (PF-ENV-007); name each such change in the report.
3. So that the tests compile, create each task as a stub in `Tasks/<Entity>/<TaskName>.cs` whose
   `AddValidations()` and `DoExecute()` throw `NotImplementedException`. Do not register it yet.
4. Add every new file to its project file — otherwise it is silently left out of the build
   (PF-BUILD-007). Build the test project with zero warnings.
5. Run the new tests against dev. The tests of new behavior must fail, because the task is not
   deployed. A test such as "a valid record is saved", or a no-change case, may pass already; that is
   correct. A failure for another reason (connection, test data) is fixed now.

## 3. Implement

For each task:

1. **Task** — replace the stub: `AddValidations()` from the contract's `trigger` and `preconditions`
   (when the task runs), `DoExecute()` from `rules` and `dataAccess` (what it does, including the
   rejection with `DataverseValidationException`). Supporting logic goes to `Features/<FeatureName>/`
   only when it is large or shared.
2. **Plugin** — add `RegisterTask<TaskName>(...)` at the position the plan gives, after the tasks it
   depends on. In `Register(...)`, extend the existing step or add the new one exactly as the plan says.
3. **IDs of new steps and images** — run `New-Guid` in the shell, once per ID, and use its output.
   Never write a GUID yourself and never copy one (PF-REG-002/003). An existing step or image keeps its ID.

## 4. Check offline

Run the fast loop from `verify.md`: build `Logic`, `Plugins` and the tests with zero warnings, then
`manifest` from the freshly built DLL and `validate`. A non-zero exit code is a stop: fix and repeat.

Then **compare the manifest with the plan**. `validate` checks that the registration is well formed, not
that it is the approved one: every step in the plan's `registration:` block must be in the manifest with
the same entity, message, stage and mode, the planned filters and images, and the tasks registered in
the planned order — one step per message a `RegisterTask<T>(...)` lists (PF-REG-001). Do not deploy with a
difference you cannot explain from the plan.

## 5. Deploy to dev and run the tests

1. Deploy with the command from `verify.md` — always the CLI with `--require-expected-environment`, never
   the wrapper scripts. It refuses, before writing anything, when the connection points anywhere but
   the expected environment (PF-PROC-005).
2. Run the tests of the new tasks **and** of every task in their `sharesStepWith`, and every other
   test the plan lists to re-run. New steps can take a moment to become active: if the tests fail
   exactly as before the deployment, run them once more before you change anything.
3. A failing test is fixed by fixing the task: change it, repeat steps 4 and 5. Never change a test to
   fit the implementation (PF-ENV-007). When the test of task A fails with task B's message, the
   cause is task B or the repository's default record.

## When to stop

Stop, say exactly what is needed, and wait:

- The plan leaves out something you would have to invent: a rule, a value, a message.
- The dev environment is not named anywhere, or a check refuses the connection. Never bypass, remove
  or edit the expected URL to get past it.
- The connection string, the `pac` sign-in or a permission is missing. The user sets these; never ask
  for a secret in the chat, and never print one.
- A type or attribute is still missing after generating: it does not exist in Dataverse. Creating it is
  the user's decision.
- A test itself is wrong, or the same test still fails after three attempts to fix the task.

An open question that was approved without an answer is not a reason to stop: use the plan's
recommendation, in the narrowest literal reading of the requirement — no added limits, lengths,
formats or triggers — and name the choice in the report.

## Report

- For each requirement: the task, its tests, and whether they pass on dev.
- What was deployed, and to which environment. If nothing was, why, and what is therefore not verified.
- The build, `manifest` and `validate` results, and any difference from the plan with its reason. If the CLI has only
  `deploy`, say that `manifest` and `validate` were skipped.
- Changes outside the new tasks: existing tests, repositories, generated types, settings.

## Never

- Deploy to, or run tests against, anything but the expected dev environment. Test and production are
  deployed by the team's pipeline.
- Mock Dataverse or `IOrganizationService` (PF-TEST-001), weaken an assertion, or leave out a planned test.
- Change registration beyond what the plan says, or switch from `DataServiceProvider` to
  `OrganizationServiceProvider` or another data context without the plan saying so (PF-DATA-001/002).
- Commit, push or open a pull request unless the user asks.
