# Build plugins with AI

Your solution can carry the framework's instructions for **Claude Code, GitHub Copilot and Codex**. You
describe the requirements in plain language and approve a plan; the agent writes the tests and the
code, deploys to your dev environment and runs the tests there.

> [!NOTE]
> The instructions ship with the `Pillaro.Dataverse.PluginFramework` package from version **1.3.0** and
> always match the version your solution uses.

---

## 1. Get the instructions into your solution

| Your solution | What to do |
|---|---|
| New, from the [`dotnet new` template](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) | Nothing, they are already there |
| New, from the [Visual Studio template](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate) | Build once, then run `Tools\AI\SyncAiInstructions.bat` in the `Logic` project |
| Existing, on the framework | Update the framework and testing packages to 1.3.0 or newer, build, then run the same script |

Run the script again after every package update. Commit what it writes, and start a new agent session so
the skills are loaded. Content you add to `AGENTS.md`, `CLAUDE.md` or `.github/copilot-instructions.md`
outside the marked block is kept.

**In Claude Code and VS Code you can install a [plugin](../../plugin/README.md) instead.** It has the same skills and rules
in it, and it can also create the solution or get an existing one ready. It shows the commands and asks before it
changes anything.

- Claude Code:

  ```text
  /plugin install dataverse-plugin-framework --marketplace Pillaro-Standard/Dataverse-Plugin-Framework
  ```

- VS Code with GitHub Copilot: [install the plugin](https://vscode.dev/redirect?url=vscode%3A%2F%2Fchat-plugin%2Finstall%3Fsource%3DPillaro-Standard%252FDataverse-Plugin-Framework%26plugin%3Ddataverse-plugin-framework)

---

## 2. Set up the dev environment once

The agent can plan without any of this. It needs it to write tests, deploy and run them.

1. Import the framework solution, see [Getting Started](../plugins/getting-started.md#1-import-the-framework-solution).
2. In the `Plugins` project's `PillaroSettings.json`, set `solution` and
   `profiles.debug.expectedEnvironmentUrl` to your dev environment.
3. In the test project's `appsettings.json`, set `ExpectedEnvironmentUrl` to the same URL.
4. Put the connection string where the tools read it: the `DV_CONN` environment variable for deployment,
   `appsettings.Development.json` or the `ConnectionStrings__Dataverse` variable for the tests. Never paste
   it into the chat. Projects from the templates git-ignore `appsettings.Development.json`; in a solution from
   template 1.0.3 or older, or without a template, add it to `.gitignore` first.
5. Sign in with `pac auth create`, so the agent can generate missing early-bound types.

> [!IMPORTANT]
> `expectedEnvironmentUrl` is the permission to deploy. Without it the agent does not deploy, and a
> connection to any other environment is refused before anything is written. Test and production stay
> with your own pipeline.

---

## 3. Work in two steps

| Step | Skill | Result |
|---|---|---|
| Plan | `dataverse-plugin-plan` | Plugins, tasks, plug-in steps and tests for each requirement, plus questions about what is missing. No code. **You approve it.** |
| Build | `dataverse-plugin-build` | All approved tasks: tests first, implementation, offline checks, deployment to dev, tests on dev, and a report |

In Claude Code, start with a slash command. In Copilot and Codex, pick the skill or ask for it by name:

```text
/dataverse-plugin-plan When a contact's phone number is saved, store it in the international format,
for example 777 123 456 as +420777123456. A contact without an e-mail and a phone cannot be saved.
```

Answer the questions, approve the plan, then:

```text
/dataverse-plugin-build
```

The build stops only when it needs something from you, for example a missing connection or a rule the
plan leaves out. Review the result like any other change; the agent does not commit unless you ask.

---

## What is in the instructions

| Path in your solution | Content |
|---|---|
| `AGENTS.md`, `CLAUDE.md`, `.github/copilot-instructions.md` | Entry points with the hard boundaries |
| `.pillaro/ai/` | Rules with stable IDs, the analysis workflow, exact verification commands, reference code |
| `.claude/skills/`, `.agents/skills/` | The two skills |
| `.github/instructions/` | Copilot instructions per file type |
| `.pillaro/project-setup.md` | Paths and conventions of your solution; yours to edit |

## ➡️ Related documents

- [Analysis → Plugin → Task Workflow](./analysis-workflow.md) - how a requirement becomes a plan, with worked examples
- [Rule catalog](./rules/) - the rules the agents follow
- [Verification commands](./verify.md) - build, `manifest`, `validate`, deployment and tests
- [Deployment Plugins](../plugins/deployment-plugins.md#name-the-environment-a-profile-may-deploy-to) - the environment check
