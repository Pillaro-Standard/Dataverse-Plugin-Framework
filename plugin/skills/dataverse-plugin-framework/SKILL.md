---
name: dataverse-plugin-framework
description: "Sets up and starts work with the open-source Pillaro Dataverse Plugin Framework for Dataverse / Dynamics 365 plugins in C#. Use when someone wants to create a new Dataverse plugin project or solution, add AI instructions to a solution that uses the framework, update it to a version that has them, or turn requirements into plugins in such a solution. Creates the solution from the framework's template, builds it, fills in the dev environment settings, then hands over to the solution's own dataverse-plugin-plan and dataverse-plugin-build skills. Shows what it will do and asks before it changes anything."
---

# Pillaro Dataverse Plugin Framework

The [Pillaro Dataverse Plugin Framework](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework)
(Apache-2.0) splits Dataverse plugins into a thin deployment assembly (`Plugins`) and one class per
business rule (`Logic`), registers plug-in steps in code, and tests them against a real dev environment
(`Tests`). This skill gets a solution to the point where requirements can be planned and built.

The skills that do that work, `dataverse-plugin-plan` and `dataverse-plugin-build`, are files in the
solution. They come with the framework's template and NuGet package, so they match the framework version
the solution uses.

## 1. Find out where the user stands

Only read: look for a solution file, project files and `AGENTS.md` in the working folder. Take the first case
that applies.

| What you find | Go to |
|---|---|
| `AGENTS.md` with a line starting `<!-- pillaro:begin`, and `.pillaro/ai/` | [Work in the solution](#5-work-in-the-solution) |
| A project referencing `Pillaro.Dataverse.PluginFramework` | [Add the instructions](#3-add-the-instructions-to-an-existing-solution) |
| Dataverse plugins without the framework | [Plugins without the framework](#6-plugins-without-the-framework) |
| None of these | [Create a solution](#2-create-a-solution) |

**Before the first change, show the user in one message** the folder, the commands you will run and what they
create, and wait for a yes. One yes covers the whole list. Asking you to create the project is not that yet:
the user has not seen the name, the folder and the commands.

## 2. Create a solution

1. **Agree on the name and folder.** The name becomes the namespace and assembly name, for example `Contoso.Crm`
   gives `Contoso.Crm.Logic`, `Contoso.Crm.Plugins` and `Contoso.Crm.Tests`. If the user gave none, ask. The
   target is a new or empty folder (one with only `.git` counts as empty); never create into a folder that has files
   in it.
2. **Check the tools:** Windows, and `dotnet --list-sdks` shows 8.0 or newer. If not, say what is missing and
   stop. Installing tools is the user's decision.
3. **Create and build** after the user's yes:

   ```text
   dotnet new install Pillaro.Dataverse.PluginTemplate.DotNetNew
   dotnet new pillaro-dataverse-plugin-dotnet -n <Name> -o <Folder>
   dotnet build <Folder>/<Name>.slnx
   ```

   If `dotnet new` reports more than one matching template, or an old version is already installed, run
   `dotnet new uninstall Pillaro.Dataverse.PluginTemplate.DotNetNew` until it is gone and install it again.
   If the build reports a missing .NET Framework 4.6.2 targeting pack, the user installs the
   ".NET Framework 4.6.2 Developer Pack".
4. **Check the result:** the build has no errors, and `AGENTS.md`, `.pillaro/ai/` and `.claude/skills/` are in
   the folder. If they are missing, the template is older than 1.1.0: continue with
   [Add the instructions](#3-add-the-instructions-to-an-existing-solution).
5. Continue with [Settings](#4-settings).

Do not add plugins or tasks of your own at this point, and leave the example ones in place.

## 3. Add the instructions to an existing solution

The instructions need `Pillaro.Dataverse.PluginFramework` **1.3.0 or newer** (a `1.3.0-rc` counts). Read the version
in the project files.

1. **Older version:** propose the update of `Pillaro.Dataverse.PluginFramework` in every project that references it and
   of `Pillaro.Dataverse.PluginFramework.Testing` in the test project. Read the
   [changelog](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/CHANGELOG.md) and name what
   concerns this solution. Update only after the user's yes, with `dotnet add <project> package <id>`; projects
   in the old non-SDK format are updated by the user in Visual Studio.
2. **Build the solution.** The build generates `Tools/AI/` in the project that holds the logic, and `Tools/ILMerge/`,
   `Tools/Deployment/` and `PillaroSettings.json` where they are missing, so their absence before the build is not a
   fault. If the build fails, find the cause and report it; ask before you change project files.
3. **Write the instructions** with the script from that folder:

   ```text
   powershell -NoProfile -ExecutionPolicy Bypass -File <project>/Tools/AI/SyncAiInstructions.ps1
   ```

   It writes `AGENTS.md`, `CLAUDE.md`, `.pillaro/`, `.claude/skills/`, `.agents/skills/` and the Copilot files into the
   solution root. The team's own text in `AGENTS.md`, `CLAUDE.md` and `.github/copilot-instructions.md` is kept.
4. Check the project paths in `.pillaro/project-setup.md`. Then check what `AGENTS.md` says about projects generated from
   an older template (`ProxyTypesAssemblyAttribute`, `EnableDefaultCompileItems`), and that git ignores
   `appsettings.Development.json`. Report what is missing and offer to fix it.
5. Continue with [Settings](#4-settings).

## 4. Settings

Ask once, in one message, for what you do not know. The user may leave any of it for later; planning works without it.

| Setting | Where |
|---|---|
| Unique name of the Dataverse solution the plugins belong to | `solution` in the `Plugins` project's `PillaroSettings.json` |
| URL of the **dev** environment | `profiles.debug.expectedEnvironmentUrl` in the same file **and** `ExpectedEnvironmentUrl` in the test project's `appsettings.json` |

The URL is the permission to deploy: the deployment refuses any other environment. Never fill in a test or
production URL.

These steps stay with the user. List the ones that are not done:

- Import the framework's managed solution into the dev environment
  ([guide](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/getting-started.md#1-import-the-framework-solution)).
- Put the connection string into the `DV_CONN` environment variable for deployment, and into
  `appsettings.Development.json` or `ConnectionStrings__Dataverse` for the tests. Check that git ignores
  `appsettings.Development.json`; if not, add it to `.gitignore`.
- Sign in with `pac auth create`, needed to generate early-bound types.

Never ask for a connection string or a secret in the chat, and never open or print one.

Then report in a few lines what was created, what is left for the user, and the next step.

## 5. Work in the solution

- **New requirements:** use the solution's `dataverse-plugin-plan` skill. It writes a plan and no code; the user
  approves it.
- **An approved plan:** use the solution's `dataverse-plugin-build` skill. It writes the tests and the code, deploys
  to the dev environment and runs the tests there.

If these skills are not offered in this session, because the solution was created a moment ago or lies in a
subfolder, read `AGENTS.md` and `.claude/skills/<skill>/SKILL.md` in the solution and follow them from the solution
root. For later work, tell the user to open a new session in that folder.

If the user already described requirements, go straight on to the plan. Never write plugin code without an approved
plan.

## 6. Plugins without the framework

Do not migrate anything on your own. Say in a few lines what would change: plugins become thin shells, each
business rule becomes a task with its own tests, and steps are registered in code. Offer to create a new framework
solution next to the existing one, so that new requirements start there and old plugins move over one by one. The
user decides.

## Never

- Change, delete or overwrite the user's existing code while setting up.
- Deploy, import a solution or change anything in Dataverse from this skill.
- Commit, push or install tools unless the user asks.
