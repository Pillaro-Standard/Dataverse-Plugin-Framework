# Dataverse Plugin Framework — agent plugin

Turns plain-language requirements into tested C# plugins for Microsoft Dataverse and Dynamics 365, on the open-source
[Pillaro Dataverse Plugin Framework](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework). For Claude Code and
for GitHub Copilot in VS Code.

## Skills

| Skill | What it does |
|---|---|
| `dataverse-plugin-framework` | Creates a solution from the framework's template, or gets an existing one ready, and fills in the settings of your dev environment |
| `dataverse-plugin-plan` | Turns requirements into a plan of plugins, tasks, plug-in steps and tests, and asks about what is missing. Writes no code. **You approve the plan** |
| `dataverse-plugin-build` | Carries out the approved plan: writes the tests and the code, checks the build and the registration, deploys to your dev environment and runs the tests there |

The rules and examples a skill follows are in its `references/` folder, for example
[`dataverse-plugin-build/references/`](skills/dataverse-plugin-build/references/).

## Examples

```text
Create a new Dataverse plugin project named Contoso.Crm.
```

```text
Plan this: a contact without an e-mail and a phone cannot be saved. Show the message "Fill in an e-mail or a phone."
```

```text
The plan is approved, build it.
```

## Install

**Claude Code:**

```text
/plugin install dataverse-plugin-framework --marketplace Pillaro-Standard/Dataverse-Plugin-Framework
```

**VS Code with GitHub Copilot:** [install the plugin](https://vscode.dev/redirect?url=vscode%3A%2F%2Fchat-plugin%2Finstall%3Fsource%3DPillaro-Standard%252FDataverse-Plugin-Framework%26plugin%3Ddataverse-plugin-framework),
or run *Chat: Add Plugin Marketplace*, enter `Pillaro-Standard/Dataverse-Plugin-Framework` and install the plugin from the
list. *Install Plugin from Source* does not find it: the plugin is in a subfolder of the repository.

## Requirements

- Windows, .NET SDK 8.0 or newer and the .NET Framework 4.6.2 Developer Pack
- To build and deploy: a Dataverse dev environment with the framework's solution, and the Power Platform CLI (`pac`).
  Creating a solution and planning work without them.

The skills need your files and a shell. In a chat without them only planning works.

## What it runs, downloads and sends

The plugin has only text files: no hooks, no MCP server, no scripts, no telemetry. Everything it tells the assistant to
follow is in this folder. The assistant works in your project with your tools:

- **`dotnet`** installs the template and restores packages from
  [nuget.org](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew), creates and builds the solution
  and runs the tests. The build runs the framework package's own MSBuild steps, such as merging assemblies.
- **The framework's command-line tool**, part of its NuGet package, checks the registration and deploys to Dataverse.
- **`pac modelbuilder`** reads table definitions from Dataverse and generates C# classes.

In Claude Code the skills may read files without asking (`allowed-tools: Read`), because their rules are in the plugin's
folder, outside your project. Every other permission is yours to give. The assistant asks before it creates or updates a solution, and it builds only a plan you approved. It deploys
only to the dev environment you named in the settings; the tool refuses any other. It never asks for a connection string or a password
in the chat. Nothing is sent to Pillaro, see [Privacy](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/ai/plugin-privacy.md).

The template also puts instructions for AI agents into the new solution (`AGENTS.md`, `CLAUDE.md`, `.pillaro/`), so
that colleagues without this plugin work by the same rules. They are plain text files you can read, change or delete.

## Support and license

Questions and bugs: [Issues](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/issues) and
[Discussions](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/discussions). License: Apache-2.0.

Microsoft, Dataverse, Dynamics 365 and Visual Studio Code are trademarks of Microsoft. This plugin is made by Pillaro and
is not affiliated with Microsoft.
