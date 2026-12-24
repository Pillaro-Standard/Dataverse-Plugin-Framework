---
name: dataverse-plugin-framework
description: "Sets up C# solutions for Dataverse / Dynamics 365 plugins on the open-source Pillaro Dataverse Plugin Framework. Use when someone wants to create a new Dataverse plugin project or solution, get an existing solution on the framework ready for planning and building plugins, or update the framework in it. Creates the solution from the framework's template, builds it and fills in the dev environment settings. Shows what it will do and asks before it changes anything. For requirements use dataverse-plugin-plan, for an approved plan dataverse-plugin-build."
allowed-tools: Read(~/.claude/plugins/**/dataverse-plugin-framework/**)
---

# Set up a solution on the Pillaro Dataverse Plugin Framework

The Pillaro Dataverse Plugin Framework (Apache-2.0) splits Dataverse plugins into a thin deployment assembly
(`Plugins`) and one class per business rule (`Logic`), registers plug-in steps in code, and tests them against a
real dev environment (`Tests`). This skill gets a solution to the point where requirements can be planned and
built. That work is done by the plugin's two other skills:

- `dataverse-plugin-plan` turns requirements into a plan the user approves.
- `dataverse-plugin-build` carries the approved plan out.

The rules all three follow are part of this plugin: [`AGENTS.md`](references/AGENTS.md).

## 1. Find out where the user stands

Only read: look for a solution file and project files in the working folder. Take the first case that applies.

| What you find | Go to |
|---|---|
| A project referencing `Pillaro.Dataverse.PluginFramework` | [Get an existing solution ready](#3-get-an-existing-solution-ready) |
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
4. **Check the result:** the build has no errors and the projects reference `Pillaro.Dataverse.PluginFramework`
   1.3.0 or newer. If the version is older, an old template was used: uninstall it as above and tell the user
   before you create the solution again.
5. Continue with [Settings](#4-settings).

Do not add plugins or tasks of your own at this point, and leave the example ones in place.

## 3. Get an existing solution ready

Read the version of `Pillaro.Dataverse.PluginFramework` in the project files, and of
`Pillaro.Dataverse.PluginFramework.Testing` in the test project. Planning works with any version. Building needs
**1.3.0 or newer** (a `1.3.0-rc` counts): only from there can registration be checked offline and a deployment be
held to the dev environment.

1. **Older version:** propose the update of both packages in every project that references them. Say which feature
   needs it, from the version table in [`AGENTS.md`](references/AGENTS.md), and point the user to the
   framework's changelog on GitHub. Update only after the user's yes, with `dotnet add <project> package <id>`;
   projects in the old non-SDK format are updated by the user in Visual Studio.
2. **Build the solution.** The build generates `Tools/` folders and `PillaroSettings.json` where they are missing, so
   their absence before the build is not a fault. If the build fails, find the cause and report it; ask before
   you change project files.
3. **Check what an older template left out** and offer to fix it:
   - the `Plugins` project declares `ProxyTypesAssemblyAttribute` (PF-BUILD-006);
   - the `Logic` project sets `EnableDefaultCompileItems` to `false`;
   - namespaces do not contain `.Logic.Logic`;
   - git ignores `appsettings.Development.json`, and the file is not committed.
4. Continue with [Settings](#4-settings).

Colleagues who use GitHub Copilot or Codex without this plugin can get the same rules into the solution: the user
runs `Tools/AI/SyncAiInstructions.bat`, which the build generates in the `Logic` project. Mention it, do not run it.

## 4. Settings

Ask once, in one message, for what you do not know. The user may leave any of it for later; planning works without it.

| Setting | Where |
|---|---|
| Unique name of the Dataverse solution the plugins belong to | `solution` in the `Plugins` project's `PillaroSettings.json` |
| URL of the **dev** environment | `profiles.debug.expectedEnvironmentUrl` in the same file **and** `ExpectedEnvironmentUrl` in the test project's `appsettings.json` |

The URL is the permission to deploy: the deployment refuses any other environment. Never fill in a test or
production URL.

These steps stay with the user. List the ones that are not done:

- Import the framework's managed solution into the dev environment. The guide for the user is *Getting Started* in
  the framework's documentation on GitHub.
- Put the connection string into the `DV_CONN` environment variable for deployment, and into
  `appsettings.Development.json` or `ConnectionStrings__Dataverse` for the tests. Check that git ignores
  `appsettings.Development.json`; if not, add it to `.gitignore`.
- Sign in with `pac auth create`, needed to generate early-bound types.

Never ask for a connection string or a secret in the chat, and never open or print one.

Then report in a few lines what was created, what is left for the user, and the next step.

## 5. Work in the solution

- **New requirements:** use `dataverse-plugin-plan`. It writes a plan and no code; the user approves it.
- **An approved plan:** use `dataverse-plugin-build`. It writes the tests and the code, deploys to the dev
  environment and runs the tests there.

A solution created from the template has skills with the same names. They are the same skills in the version of
its framework; use either, never both for one plan.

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
