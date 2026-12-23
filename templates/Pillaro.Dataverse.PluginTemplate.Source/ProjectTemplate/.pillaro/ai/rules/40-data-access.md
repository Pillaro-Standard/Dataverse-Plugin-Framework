<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Data Access, Attribute Names, Early-Bound

> [!IMPORTANT]
> Read [`AGENTS.md`](../../../AGENTS.md) first. This file is one entry in its rule catalog.

| ID | Rule | Source |
|---|---|---|
| PF-DATA-001 | Default is `DataServiceProvider`; use `OrganizationServiceProvider` only when a direct `IOrganizationService` is required. | [data-access.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/data-access.md) |
| PF-DATA-002 | Lowest sufficient context. `Admin` is NEVER the default — it requires a code comment justifying it. When a rejection depends on a lookup the calling user might not be allowed to read (the rule would silently pass for them), the plan raises the context as an open question. | [data-access.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/data-access.md) |
| PF-DATA-003 | The chosen context MUST be visually obvious in code; do not hide it behind a helper. | [data-access.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/data-access.md) |
| PF-DATA-004 | Early-bound types are namespaced under `Logic.` (e.g. `Logic.Contact`). | [CONTRIBUTING.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/CONTRIBUTING.md) |
| PF-DATA-005 | NEVER write or edit files under `EarlyBound/`. `pac modelbuilder` generates them. | [early-bound-generation.md — File Ownership](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/early-bound-generation.md#file-ownership) |
| PF-DATA-006 | Early-bound classes live in the `Logic` project; generation runs from the `Logic` project root. This framework's own `src/` is not a layout example (see [00-architecture.md](00-architecture.md)). | decision D1, [architecture.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/architecture.md) |
| PF-DATA-007 | A missing early-bound type or attribute is generated, never worked around: NEVER hand-write a partial class, NEVER fall back to late-bound access. The plan lists what is missing; after approval add the entity to `entityNamesFilter` in `EarlyBoundSettings.json` and run `pac modelbuilder` with `--environment` set to the expected dev environment ([verify.md](../verify.md#generate-early-bound-types)). STOP when `pac` is missing or not signed in, no dev environment is named, or the attribute is still missing afterwards — it does not exist in Dataverse, and creating it is not yours to decide. | [early-bound-generation.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/early-bound-generation.md) |
| PF-DATA-008 | Wherever an API takes an attribute name as a string (validation chain, `ColumnSet`, indexers), use `Entity.Fields.X`; in `Register(...)` use typed selectors (PF-REG-007). `nameof(...)` as an attribute name is NEVER correct — it returns the C# property name, not the logical name, and the mismatch fails silently at runtime. | decision D2 |
| PF-DATA-009 | The shipped template example uses literal logical names before generation. For new business code, follow PF-DATA-007 when a required type or attribute is missing. Once generated, use `Fields` constants and typed registration selectors. | decision D2 |
| PF-DATA-010 | Updates of existing records that belong to the current operation go through `TaskContext.AddEntityToUpdate(entity, ServiceUser)`, not a direct `Update(...)`. The record id is required. Values for the record being saved in a pre-stage are merged into the target only for `ServiceUser.User` and only after all tasks ran — a later task does not see them in `ContextEntity`; set `ContextEntity` directly when the next task needs the value. Pick `ServiceUser` like a provider context (`User` default; `InitiatingUser` when the audit must show the person, e.g. post-operation Delete; `Admin` with a justification). | [task-model.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/task-model.md), `PluginBase.ApplyEntitiesToUpdate` |

## Attribute names (read this before writing your first task)

A freshly generated project from the template has **no early-bound types at all** — `ExampleTask`
uses `TaskBase<Entity>` (late-bound) and `ExamplePlugin` uses string-based registration, so the
template compiles before `pac modelbuilder` has run. That is the only place literal names belong. New
business code waits for generation: a type or attribute it needs that is missing is
listed in the plan and generated before any test or stub is written (PF-DATA-007).

```csharp
// ✅ The shipped template example only — written before any type was generated
.EntityWithAtLeastOneAttribute(ContextEntity, "firstname", "lastname")

// ✅ Business code — the generated constant
.EntityWithAtLeastOneAttribute(ContextEntity, Logic.Contact.Fields.FirstName, Logic.Contact.Fields.LastName)

// ❌ Never — compiles, but "id" is not a real attribute; task becomes silently NotValid forever
.EntityWithAtLeastOneAttribute(ContextEntity, nameof(ContextEntity.Id))
```

`nameof(...)` is still fine for things that are *not* an attribute-name argument — a log message
label (`AddLogMessageLine($"Updating {nameof(ContextEntity.Address1_Name)}")`) or a test category
(`[Trait("Category", nameof(SummarySync))]`). The rule forbids `nameof` **as the value passed where an
attribute logical name is expected**, not `nameof` in general.

## Writing: queue, don't update (PF-DATA-010)

```csharp
// ✅ Queued updates are combined per record and service user, and written once after all tasks ran.
// A nonempty record ID is required. In PreValidation or PreOperation, only ServiceUser.User writes to
// the same Entity target merge into that target after the tasks finish. For a new target without an ID,
// set its fields directly.
TaskContext.AddEntityToUpdate(new Logic.Account { Id = accountId, EMailAddress1 = email });
```

```csharp
// ❌ Direct update of a record other tasks on the same step may also change — written once per task,
// and each write re-triggers the account's own steps
OrganizationServiceProvider.User.Update(new Logic.Account { Id = accountId, EMailAddress1 = email });
```

When the merge happens matters for the next task on the step:

| The value is for | A later task on the same step reads it | Do this |
|---|---|---|
| the record being saved, needed by a later task (e.g. a normalized phone number a duplicate check compares) | from `ContextEntity` | assign `ContextEntity` directly |
| the record being saved, needed by no other task | — | queue it, or assign `ContextEntity` |
| another record | with `TaskContext.GetActualEntityToUpdate(name, id, sameServiceUser)` | queue it |

A queued write for another service user (`Admin`, `InitiatingUser`) is never merged into the target:
it is a separate update after the tasks. In a synchronous step, writes take part in the operation's
database transaction and are rolled back when the operation fails, whether queued or direct
([database transactions](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/scalable-customization-design/database-transactions)).
The queue is about writing each record once, not about transactions. Use `OrganizationServiceProvider`
/ `DataServiceProvider` directly for reads, creates and deletes.
`examples/…/Tasks/Contact/ArchiveDeletedContact.cs` and `RecordJobTitleChange.cs` are the reference.

## Reading security configuration

A rule that depends on the user's roles, teams or business unit reads `systemuserroles`, `role`,
`teammembership` and similar tables. Many users cannot read them — and those are exactly the users
the rule is meant to restrict, so in `User` context the check fails with a technical error instead
of the business message. Read security configuration in `Admin` context, with a comment saying why
(PF-DATA-002), and identify built-in roles by their role **template** id, not by name: the name
depends on the environment's language, and every business unit has its own copy of the role.

```csharp
// Admin: users being restricted by this rule usually cannot read security roles themselves.
var roleIds = DataServiceProvider.Admin.Query<Logic.SystemUserRoles>()
    .Where(x => x.SystemUserId == TaskContext.UserId)
    .Select(x => x.RoleId)
    .ToList();
```

## Choosing an execution context

```csharp
// ✅ Lowest sufficient context, visible at the call site
var relatedTasks = DataServiceProvider.User.Query<Logic.Contact>()...;

// ⚠️ Admin — only with a comment explaining why user/initiating-user context is not sufficient
// Admin is required here because settings entity pl_setting is not readable by the calling user role.
var setting = DataServiceProvider.Admin.Query<PlSetting>()...;

// ❌ Admin as an unexamined default
var contact = DataServiceProvider.Admin.Query<Logic.Contact>()...; // no justification — reject
```

```csharp
// ❌ Hiding the context behind a helper — reviewer can no longer see which context is used
var contact = GetContact(id); // what context does GetContact use? Not visible without opening it.
```

## ⚠️ Early-bound types fail only at runtime? Check the proxy-types attribute first (PF-BUILD-006)

If a task that uses early-bound types builds cleanly but fails **inside Dataverse** with either of
these, the cause is almost certainly the plugin assembly, not your task code:

```text
The specified type 'YourSolution.Logic.Contact' is not a known entity type.
```

```text
SerializationException: ... contains data from a type that maps to the name
'YourSolution.Logic:Account'. The deserializer has no knowledge of any type that maps to this name.
```

**Cause:** the sandbox resolves early-bound types only from an assembly marked with
`[assembly: Microsoft.Xrm.Sdk.Client.ProxyTypesAssemblyAttribute]`. `pac modelbuilder` puts that
attribute into the `Logic` project, but ILMerge keeps only the primary (`Plugins`) assembly's
attributes, so the merged, deployed DLL loses it. Both LINQ reads (`DataServiceProvider.X.Query<T>()`)
and early-bound writes (`Update(new Logic.Account { ... })`) then fail.

**Fix:** declare the attribute on the `Plugins` project (the template does this since this fix; older
projects may not):

```xml
<ItemGroup>
  <AssemblyAttribute Include="Microsoft.Xrm.Sdk.Client.ProxyTypesAssemblyAttribute" />
</ItemGroup>
```

Verified end-to-end: the same early-bound task failed with both errors above and passed 5/5
integration tests after adding only this attribute, with no code change. Check a built DLL with:

```powershell
[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes("bin\Release\YourSolution.Plugins.dll")).Contains('ProxyTypesAssemblyAttribute')
```

```csharp
// ❌ Never "fix" it by rewriting writes to late-bound — that routes around a build defect
// (hard boundary 2 in AGENTS.md) and leaves every other early-bound call in the solution broken.
var update = new Entity("account", ContextEntity.Id);
update["emailaddress1"] = email;
```

## ➡️ Related

- [Data Access](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/data-access.md)
- [Early-Bound Entity Generation](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/early-bound-generation.md)
- [60-registration.md](60-registration.md) — typed vs. string attribute selection at registration time
