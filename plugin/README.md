# Dataverse Plugin Framework for Claude

Creates and sets up C# solutions for Microsoft Dataverse and Dynamics 365 plugins on the open-source
[Pillaro Dataverse Plugin Framework](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework), and starts the
work from plain-language requirements to tested plugins.

## What it does

- **Creates a new solution** from the framework's template, builds it and fills in the settings of your dev environment.
- **Adds the framework's instructions** to a solution that already uses it, and updates the framework first if needed.
- **Hands over to two skills in your solution:** `dataverse-plugin-plan` turns requirements into a plan you approve;
  `dataverse-plugin-build` writes the tests and the code, deploys to your dev environment and runs the tests there.

It shows the folder and the commands, and asks before it changes anything.

## Examples

```text
Create a new Dataverse plugin project named Contoso.Crm.
```

```text
Add the AI instructions to this solution. It already uses the Pillaro framework.
```

```text
Plan this: a contact without an e-mail and a phone cannot be saved. Show the message "Fill in an e-mail or a phone."
```

## Install

```text
/plugin install dataverse-plugin-framework --marketplace Pillaro-Standard/Dataverse-Plugin-Framework
```

## Requirements

- Windows, .NET SDK 8.0 or newer and the .NET Framework 4.6.2 Developer Pack
- A Dataverse dev environment, to deploy and run the tests. Creating a solution and planning work without it.

The plugin needs access to your files and a shell, so use it in Claude Code. In a chat without them it can only
explain the steps.

## What it runs, downloads and sends

- It runs `dotnet` commands on your computer: they install the template and restore packages from
  [nuget.org](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew), create the solution and build it.
- **The template and the framework's NuGet package contain instructions for AI agents** (`AGENTS.md`, `CLAUDE.md`, rules and
  the two skills above). They are written into your solution as plain files, so you can read them before you use and
  commit them. They are kept there, not in this plugin, so that they match your version of the framework. The sources are
  public in the [framework repository](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/tree/main/ai).
- The plugin has no hooks, no MCP server and no telemetry. It collects no data and sends none to Pillaro.
- It does not connect to Dataverse. The build skill in your solution does, with the connection you set up, and it
  deploys only to the dev environment you named.
- It never asks for a connection string or a password in the chat.

## Support and license

Questions and bugs: [Issues](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/issues) and
[Discussions](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/discussions). License: Apache-2.0.

Microsoft, Dataverse and Dynamics 365 are trademarks of Microsoft. This plugin is made by Pillaro and is not affiliated
with Microsoft.
