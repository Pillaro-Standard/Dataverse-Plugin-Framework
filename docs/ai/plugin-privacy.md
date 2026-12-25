# Privacy

This page covers the *Dataverse Plugin Framework* agent plugin in [`plugin/`](../../plugin/README.md). Last changed: 24 December 2026.

**Pillaro collects nothing through this plugin.** It is a set of text files with instructions. It has no server, no
telemetry, no hooks and no MCP server, and it sends no data to Pillaro.

What happens on your side when you use it:

| Where data goes | What | When |
|---|---|---|
| Your AI assistant's provider | Your messages and the project files the assistant reads, under the terms you have with that provider | While you work with the assistant |
| [nuget.org](https://www.nuget.org) | Requests for the framework's template and packages | When a solution is created, updated or built |
| Your Dataverse dev environment | The plugin assembly and its registration, test records, and table definitions read to generate types | Only when you approve a plan and have named that environment |

- The connection to Dataverse is yours. The plugin tells the assistant not to ask for a connection string or a password,
  and not to open or print one.
- The tests create records in the dev environment and delete them afterwards. A test result can contain data from
  that environment, and the assistant reads it. Use an environment without real personal data.
- The .NET SDK and the Power Platform CLI are Microsoft tools with their own telemetry settings.

Questions: [Issues](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/issues). Report a security problem as [SECURITY.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/SECURITY.md)
describes, not in a public issue.
