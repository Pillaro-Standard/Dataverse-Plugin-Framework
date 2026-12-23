<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Analysis → Plugin → Task Workflow

> [!IMPORTANT]
> Read [`AGENTS.md`](../../AGENTS.md) first. This document is the detail behind its
> "Analysis → plugin → task workflow" section, written so a **consultant or analyst who does not
> write C#** can drive it, with an AI agent doing the breakdown and, later, the implementation.

## Who this is for

A delivery consultant gathering requirements for a Dataverse solution can produce the **intake**
below without touching code. An AI agent (or a developer) turns that intake into a **plan**
(plugins, tasks, tests) for review, and only after the plan is approved does it write code. This
keeps the expensive, hard-to-undo step — implementation — behind a cheap, human-readable checkpoint.

```text
requirement intake  →  plan (plugins + tasks + tests)  →  human review/adjust  →  execute (TDD)
     (consultant)              (AI)                          (consultant/dev)         (AI)
```

## 1. Requirement intake

One entry per business requirement. Plain language, no C#:

```yaml
requirement: R1
title: Keep the account's email in sync with its primary contact
entity: account                      # the record the rule is "about"
trigger: "primary contact is set on a new account, or changed to a different contact"
rule: >
  When an account gets a primary contact, or its primary contact is replaced by a different one,
  copy that contact's email address onto the account's own email field. Saving the account again
  with the same primary contact changes nothing — someone may have edited the account's email on
  purpose. When the primary contact is cleared, or the contact has no email address, the account's
  email stays as it is.
outcome:
  success: "Account email address matches the new primary contact's email address."
  rejection: null                    # no business rejection case
```

```yaml
requirement: R2
title: Reject forbidden words in an account name
entity: account
trigger: "account is created or its name is changed"
rule: "Account name must not contain any word from the ForbiddenWords setting."
outcome:
  success: "Account is saved."
  rejection: "Name is a forbidden word."
```

An analyst fills this in from a workshop or a ticket. It intentionally has no mention of stages,
modes, or C# types — that mapping is the AI's job in step 2.

Two fields are copied into the product **verbatim**, so the analyst owns their wording:

- `outcome.rejection` — the exact text the end user sees, **in the users' language** (for a Czech
  customer, Czech). The AI never translates, rephrases, or invents it (PF-ERR-004). If it is missing
  for a rule that rejects, the AI asks. The same text then appears unchanged in the task contract
  (`rules[].message`) and as the expected message in the rejection test.
- `trigger` — what makes the rule apply. "Changed" means a different value than before, not merely
  sent again: Dataverse runs an Update step whenever a filtered column is in the request, even with
  the same value (PF-TASK-009). If the intake does not say what happens when a value is cleared or
  resubmitted unchanged, the AI asks.
- `rule` — any concrete values (limits, lists, codes). If a value should be configurable rather than
  fixed, say so here; it then becomes a setting, not a constant in code.

## 2. Plugin breakdown

Group requirements by entity or functional area — one plugin per group (PF-PLUG-004). Two
requirements about the same entity usually share one plugin; a requirement that is really a
cross-entity capability (e.g. "recalculate a summary whenever any related activity changes") gets
its own capability-named plugin instead of being forced onto one entity's plugin.

```text
Plugin breakdown for R1, R2:
- AccountPlugin (entity: account)
    ← both R1 and R2 concern the account entity
```

State this list before writing any task — it is the first thing a reviewer checks.

`ExamplePlugin` and `ExampleTask` from the template are samples, not a home for new tasks: propose a new
`<Entity>Plugin`. They also register real steps on `contact`, so the plan that adds the first real
plugin asks whether to remove them, recommended "remove". Once that is approved, delete both files and
their `<Compile>` entries — never extend them, and never leave a `.cs` file in `Logic` that is
excluded from the build.

**Most requirements land in an existing plugin.** Before proposing a new one, look in `Plugins/` for
`<Entity>Plugin`. In a mature solution it already exists and carries many tasks; the plan then says
*extend* it, and names the existing step each new task joins (PF-REG-010):

```text
Plugin breakdown for R3 (normalize the customer's phone number):
- ContactPlugin (existing, 27 tasks)   ← extend
    R3 -> new task SetNormalizedPhoneNumber, on two existing steps — one per message:
      step "contact Create PreOperation Synchronous" (existing)
          + filtering attribute: telephone1
          images: none needed
          shares the step with: SetMandatoryFields, CheckDuplicity
      step "contact Update PreOperation Synchronous" (existing)
          + filtering attribute: telephone1
          images: none needed — normalizing a resubmitted number gives the same number
          shares the step with: CheckDuplicity, RestrictStatusChange
```

The "shares the step with" line matters for three later decisions: the task's position in the
constructor (PF-REG-011 — `SetNormalizedPhoneNumber` runs before `CheckDuplicity`, which compares
phone numbers), how the value is handed over (it is assigned to `ContextEntity` directly, so
`CheckDuplicity` sees it in the same step — a value queued with `AddEntityToUpdate` is merged into the
target only after all tasks have run, PF-DATA-010), and the test data, which must satisfy every task
on the step (PF-TEST-013). List each step separately: Create and Update steps have different
neighbours, filters and images.

## 3. Task breakdown

One task per requirement, unless a requirement clearly bundles two unrelated rules (PF-TASK-002 —
split it). For each task, write the technical contract the validation chain and the tests will both
be generated from:

```yaml
task: SetEmailFromPrimaryContact
plugin: AccountPlugin
entity: account
messages: [Create, Update]
stage: Preoperation                  # sets the record being saved: no second write
mode: Synchronous
trigger:
  filteringAttributes: [primarycontactid]
  requiredImages:
    - "pre-image on Update with primarycontactid"   # to tell a change from a resubmitted value
registration:                        # PF-REG-010 — join an existing step or add one
  steps:
    - "account Create PreOperation Synchronous"   # new, no image
    - "account Update PreOperation Synchronous"   # new, pre-image: primarycontactid
  sharesStepWith: []                 # other tasks on the same steps
preconditions:
  - "Create: primarycontactid is set"
  - "Update: primarycontactid is submitted, is not empty, and differs from the pre-image value"
rules:
  - id: R1
    description: "copy the new primary contact's email address onto the account, when it has one"
    onFailure: none                  # no rejection case for this task
dataAccess:
  context: User
  reads: [contact.emailaddress1]
  writes: [account.emailaddress1 — on the target, in PreOperation]
logging:
  messageLines: ["Email taken from primary contact {contactId}."]
tests:
  - name: CreateAccount_WithPrimaryContactEmail_CopiesEmailToAccount
    expect: success
  - name: UpdateAccount_ChangingPrimaryContact_CopiesNewContactEmail
    expect: success
  - name: UpdateAccount_ResubmittingSamePrimaryContact_KeepsEditedAccountEmail
    expect: success, no change     # the account email was edited after the contact was set
  - name: UpdateAccount_ClearingPrimaryContact_KeepsAccountEmail
    expect: success, no change
  - name: CreateAccount_PrimaryContactWithoutEmail_LeavesEmailUnset
    expect: success, no change
```

```yaml
task: ValidateAccountName
plugin: AccountPlugin
entity: account
messages: [Create, Update]
stage: Prevalidation
mode: Synchronous
trigger:
  filteringAttributes: [name]
  requiredImages: []
registration:
  steps:
    - "account Create PreValidation Synchronous"   # new
    - "account Update PreValidation Synchronous"   # new
  sharesStepWith: []
preconditions:
  - "name is present in the target entity"
rules:
  - id: R2
    description: "name must not contain a word from the ForbiddenWords setting"
    onFailure: userMessage           # → DataverseValidationException in DoExecute()
    message: "Name is a forbidden word."   # verbatim from the intake, users' language
dataAccess:
  context: User
  reads: [pl_setting.ForbiddenWords]
logging:
  messageLines: []
tests:
  - name: CreateAccount_WithAllowedName_Succeeds
    expect: success
  - name: CreateAccount_WithForbiddenName_ShouldBeRejected
    expect: rejected                 # test sees FaultException<OrganizationServiceFault> (PF-TEST-008)
    message: "Name is a forbidden word."   # the same text, expected in ex.Detail.Message
```

This is the review artifact: a developer or the consultant who wrote the intake can check it against
the original requirement without reading any code. **Adjust the plan here** — add a missing
precondition, split a task, change a message list — before anything is implemented. Changing the
plan after code exists is possible but costs more; changing it now costs a text edit.

## 4. Execute (TDD)

Once the plan is approved, the rest runs without a stop between tasks (`dataverse-plugin-build`):

1. Write its tests from the `tests:` list — happy path(s), the rejection path where `onFailure` is
   set, and the skip or no-change cases the preconditions define (PF-TEST-005). Run them: the tests of
   new behavior fail (task class doesn't exist yet, or is a stub).
2. Implement the task: `AddValidations()` from `trigger` and `preconditions` — when the task runs;
   `DoExecute()` from `rules` and `dataAccess` — what it does, including the rejection when a rule
   is broken (PF-TASK-008).
3. Implement or extend the plugin's `RegisterTask<T>(...)` (runtime) and `Register(...)` (deployment
   metadata) from the `registration:` block — extend the existing step where the plan says so, place
   the `RegisterTask<T>(...)` call in execution order — see
   [`.pillaro/ai/rules/60-registration.md`](rules/60-registration.md).
4. Run the fast loop ([`.pillaro/ai/verify.md`](verify.md)): build, `manifest`, `validate`, and compare
   the manifest with the `registration:` block — every step and image the plan names, with its
   filters, and nothing else.
5. Deploy to the dev environment the team named, and nowhere else (PF-PROC-005).
6. After deployment, run the new task's tests **and the tests of every task in `sharesStepWith`**
   against the dev environment (PF-ENV-*). A new task on a shared step can break its neighbours —
   a wider filtering attribute set, a stricter rejection, or a changed value makes their tests fail
   even though their code did not change.
   A new **rejection** reaches further than its own step: list every existing test that sends the same
   message to the same entity, at any stage, whose data the new rule would reject (a test that clears
   the e-mail, when the new rule requires an e-mail or a phone). Put each in the plan — the data change
   it needs, or the conflict between the two requirements as a question.

## What the plan looks like when it is done

The review artifact the consultant signs off, one block per requirement:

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

## Where this lives per tool

Claude Code, GitHub Copilot and Codex run this workflow with the same two skills. A person reviews
the plan between them:

- [`dataverse-plugin-plan`](../../.claude/skills/dataverse-plugin-plan/SKILL.md) — sections 1–3 of this document,
- [`dataverse-plugin-build`](../../.claude/skills/dataverse-plugin-build/SKILL.md) — section 4, for all approved tasks.

Every tool reads the rules through `AGENTS.md` (Claude Code through `CLAUDE.md`, which imports it).
GitHub Copilot also applies the instructions in [`.github/instructions/`](../../.github/instructions/)
automatically by file path. None of these may contradict this file or [the rules](rules/).

## ➡️ Related

- [AGENTS.md](../../AGENTS.md)
- [Acceptance checks for the AI skills](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/ai/skill-acceptance.md) — the same requests in every assistant
- [Rule catalog](rules/)
- [AI instructions analysis §8](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/ai/ai-instructions-analysis.md#8-pipeline-analýza--task-hlavní-konkurenční-výhoda) — the original design note this workflow implements
