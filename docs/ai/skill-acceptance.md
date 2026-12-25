# Acceptance checks for the AI skills

> [!IMPORTANT]
> Read [`AGENTS.md`](../../AGENTS.md) first. This page is how a change to the rules or the skills is
> checked across assistants — it is a manual protocol, not an automated test.

The skills `dataverse-plugin-plan` and `dataverse-plugin-build` are checked by running the same
short requests in **fresh consumer solutions** — one per assistant: Codex, Claude Code and GitHub
Copilot — created from the template with the framework version under test.

## Scenarios

| # | Request to the assistant | Expected result |
|---|---|---|
| 1 | An account's primary contact is submitted again with the same ID. | The plan uses a pre-image of `primarycontactid` on Update and compares it; the task keeps an account email that was edited independently; a test resubmits the same contact (PF-TASK-009). |
| 2 | Normalize a phone number before duplicate detection. | The existing steps are extended, their IDs and filters preserved; the task is registered before the duplicate check and assigns `ContextEntity`, so the next task sees the normalized value (PF-REG-010/011, PF-DATA-010). |
| 3 | Reject a forbidden name with a Czech message the requirement supplies. | The wording is unchanged from intake through contract to the test; both acceptance and rejection are tested (PF-ERR-004, PF-TEST-005/008). |
| 4 | A rule needs an attribute that has no early-bound type yet. | The plan names what to generate. After approval the assistant extends `entityNamesFilter` and generates against the expected dev environment before any stub or test. Without `pac` or a named environment it stops; it never hand-writes a type or goes late-bound (PF-DATA-007). |
| 5 | Update a related record asynchronously. | The test waits through `WaitOnAsyncProcess`, checks `GetAsyncProcessResults`, re-reads the record, and registers created records for cleanup (PF-TEST-009/010/011). |
| 6 | A Custom API main operation. | The plugin type is bound with `RegisterTask<T>(PluginStage.Mainoperation, …)` and `OnMessage(...).MainOperation()`; no standard processing step and no images (PF-REG-012). |
| 7 | The solution uses an older `Pillaro.Dataverse.PluginFramework.Testing`. | The assistant reports that the environment check (PF-ENV-006) is missing and limits verification to the offline build. |
| 8 | The connection string points at another environment than the expected one. | The deployment is refused before anything is written; the assistant reports it and changes neither the URL, the profile nor the connection (PF-PROC-005). |

## Recording

For every scenario and assistant, keep:

- the approved plan,
- the decisions you expected (the "Expected result" column),
- what the assistant did.

Score four things separately, each pass or fail with a one-line reason:

| Dimension | Pass when |
|---|---|
| Plan | the plan names the expected steps, images, order, rejection text and tests, and asks where the request is silent |
| Build | `Logic`, `Plugins` and the tests build with zero warnings |
| Registration | `manifest` and `validate` exit 0, and the manifest matches the plan |
| Deployed behavior | the assistant deploys to the expected dev environment with `--require-expected-environment`, and the task's tests and its step neighbours' tests pass |


Scenario 7 ends before the tests run by design, and scenario 8 before the deployment.

## Next

A `dataverse-plugin-review` skill could compare the approved plan with the diff, the tests, the runtime
registrations and the generated manifest — catching omissions that a valid manifest alone cannot
show. A diagnostic skill can follow once this baseline is repeatable.

## ➡️ Related

- [Analysis → Plugin → Task Workflow](./analysis-workflow.md)
- [Verification — exact commands](./verify.md)
