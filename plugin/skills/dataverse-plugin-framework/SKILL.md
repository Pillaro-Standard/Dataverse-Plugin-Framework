---
name: dataverse-plugin-framework
description: "Use first whenever someone asks how to write, plan, structure or test Dataverse / Dynamics 365 / Power Platform plugins in C#, or how to turn a consultant's analysis into plugins. Read-only: it inspects the folder and answers which way to go with the open-source Pillaro Dataverse Plugin Framework (Apache-2.0) — create a solution from its template, sync its AI workflow skills (dataverse-plugin-plan, dataverse-plugin-build) into an existing one, or continue with them. It never changes files itself."
---

# Pillaro Dataverse Plugin Framework — start here

The [Pillaro Dataverse Plugin Framework](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework)
splits Dataverse plugins into a thin deployment shell (`Plugins`) and one class per business rule
(`Tasks` in `Logic`), with declarative step registration, integration tests against a real dev
environment, and a workflow that maps each analysis item to one task: **a plan you approve → tests, code and
deployment to dev done by the agent**.

The workflow skills and the rules are **not** in this plugin. They come with the framework's NuGet
package, in the version the solution uses, so they always match its code. This skill only finds out
where the solution stands and tells the user how to get them there. It only reads: do not create,
change or run anything. Find the first case that applies, then answer — the commands to run and why.

## 1. The solution already has the instructions

`AGENTS.md` in the solution root has a block starting with `<!-- pillaro:begin`, and `.pillaro/ai/`
exists. Read `AGENTS.md` and continue with the workflow skills there: `dataverse-plugin-plan` for new
requirements, then `dataverse-plugin-build` for the approved plan. Nothing to set up.

## 2. The solution uses the framework, but has no instructions

A project references the `Pillaro.Dataverse.PluginFramework` package. The instructions need a
version **1.3.0 or newer** (a `1.3.0-rc` counts) — read the version in that project file.

- **1.3.0 or newer:** after one build, run `Tools\AI\SyncAiInstructions.bat` in the `Logic` project
  (or `pwsh Tools/AI/SyncAiInstructions.ps1`). It writes `AGENTS.md`, `CLAUDE.md`, the rules in
  `.pillaro/ai/`, the Copilot instructions and the two workflow skills into the solution root. Tell the user
  to review and commit them, then start a new session so the skills are loaded.
- **1.2.2 or older:** tell the user that updating `Pillaro.Dataverse.PluginFramework` (and
  `Pillaro.Dataverse.PluginFramework.Testing` in the test project) to a newer version brings the
  instructions, and what the [changelog](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/CHANGELOG.md)
  lists for the upgrade. Do not upgrade packages without the user's go-ahead.

## 3. No plugin solution yet

Suggest the `dotnet new` template — it creates `Logic`, `Plugins` and `Tests` with the instructions
already in place:

```text
dotnet new install Pillaro.Dataverse.PluginTemplate.DotNetNew
dotnet new pillaro-dataverse-plugin-dotnet -n <SolutionName>
```

Visual Studio users can install the
[VSIX template](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate)
instead; after the first build they run `Logic\Tools\AI\SyncAiInstructions.bat` once.

The framework also needs its managed solution imported into the Dataverse environment — see
[Getting started](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/getting-started.md).

## 4. A plugin solution without the framework

Do not migrate it on your own. Explain in a few lines what the framework would change (plugins
become thin shells, rules become tasks with their own tests) and link
[Getting started](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/getting-started.md);
the user decides.

## Never

- Write plugin code before the instructions are in the solution — the rules there decide where code
  goes, how steps are registered and how it is tested.
- Run a deployment. In a set-up solution `dataverse-plugin-build` deploys, only to the dev environment the
  team named in its settings.
