# Agent plugin and its catalogs

How the plugin for Claude Code and VS Code in [`plugin/`](../../plugin/README.md) is changed, tested, released and
listed. This is maintainer documentation; users read [Build plugins with AI](../ai/README.md).

## How it relates to the other AI instructions

The same skills and rules reach a user in two ways:

| Way | For | Version |
|---|---|---|
| Files in the solution, written by `ai-sync` or the project template | Claude Code, GitHub Copilot, Codex | matches the framework package in the solution |
| The plugin | Claude Code, VS Code and Copilot CLI | the latest one, `version` in `plugin/.claude-plugin/plugin.json` |

The plugin also has a third skill, `dataverse-plugin-framework`, which creates a solution or gets an existing one ready.
The plugin carries its own copy of the rules because the catalogs require it: what a reviewer reads must be what the
agent follows, so a plugin may not load its instructions from a NuGet package or another place.

## What is generated

| File | Edit here |
|---|---|
| `plugin/README.md`, `plugin/.claude-plugin/`, `plugin/skills/dataverse-plugin-framework/SKILL.md` | in place |
| The plan and build skills, every `references/` folder, `plugin/plugin.json` | the sources in `ai/`, `docs/ai/`, `.github/instructions/` and `examples/` |
| Privacy page | [`docs/ai/plugin-privacy.md`](../ai/plugin-privacy.md) |

## Change the plugin

1. Edit the source.
2. Raise `version` in `plugin/.claude-plugin/plugin.json`. Installed plugins update only when it changes.
3. Run the generators and commit the result. The PR build runs both with `-Check`.

   ```powershell
   ./scripts/Update-TemplateAiInstructions.ps1
   ./scripts/Update-AgentPlugin.ps1
   ```

4. Validate, then try it (next section).

   ```powershell
   claude plugin validate plugin --profile directory --strict
   ```

5. Add a line to `CHANGELOG.md`, open a pull request to `develop`, and merge `develop` to `main` with a merge commit.
   Every way of installing the plugin reads `main`, so a merge to `main` is the release of the plugin. It needs no tag.

Update the README and the privacy page in the same change when the plugin starts to run, download or send something new.
The answers in the catalog's form refer to them.

## Try it before the merge

Push the branch and install from it, in a test folder. An installed plugin behaves differently from `--plugin-dir`: its
files are outside the project, so reading them needs the `allowed-tools: Read` in the skills.

```powershell
claude plugin marketplace add "https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework.git#<branch>" --scope local
claude plugin install dataverse-plugin-framework@pillaro --scope local
```

Check at least that the plan skill reads its `references/` and writes a plan and no code, and that the build skill stops
when an early-bound type or the dev environment is missing. Neither needs a Dataverse connection. In an unattended run
(`claude -p`) allow the `Skill` tool, otherwise the skills do not load and the result says nothing about the plugin.
[Acceptance checks](../ai/skill-acceptance.md) cover the rules themselves.

## Claude's plugin directory

- Submission, status and settings: [claude.ai/directory/manage](https://claude.ai/directory/manage), with the account that
  submitted the plugin. Documentation: [submit](https://claude.com/docs/plugins/submit.md) and
  [checklist](https://claude.com/docs/plugins/pre-submission-checklist.md).
- The directory follows the `plugin` folder on `main` and checks it for new commits about every 6 hours. Nothing is
  submitted again for a new version. Whether a version goes live by itself depends on *Auto-publish* on the plugin's page.
- If a scan fails, later versions wait too, until an Anthropic reviewer clears the plugin. Test before the merge.
- The `name` in `plugin.json` is permanent.

The directory's form checks more than `claude plugin validate` does. For a publisher without *Verified* status it refused
these in December 2026:

| Refused | What we do | Checked by `Update-AgentPlugin.ps1` |
|---|---|---|
| Files named `AGENTS.md`, `CLAUDE.md` or `CLAUDE.local.md` | The rules are in `references/framework-rules.md` | yes |
| Code outside a fenced block, such as a `.cs.txt` example | Examples are Markdown files with a code block | file types only |
| `allowed-tools` other than plain `Read`, `Grep`, `Glob`, `LS` | `allowed-tools: Read` | yes |
| Path patterns such as `**/*.cs` in front matter | The generator leaves the front matter of instruction files out | yes |
| The icon, reported as an image the plugin's code could run, by way of `PRIVACY.md` | The privacy page is outside `plugin/`. The exact rule is not documented; the finding went away with the file | no |

To check a branch the way the directory does, validate its address in the form
(`https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/tree/<branch>/plugin`) and leave without submitting.
Use a branch name without a slash. The warnings about listing fields (`icon`, `privacyPolicyUrl` and similar) and the one
about a credential do not stop a version.

## Awesome Copilot

[Awesome Copilot](https://awesome-copilot.github.com) is the community catalog that GitHub maintains. Our submission is
[github/awesome-copilot#7496](https://github.com/github/awesome-copilot/issues/7496); a maintainer decides with
`/approve` or `/reject`.

- The listing is pinned to one commit and version, so **a new version of the plugin does not reach it by itself**. Once
  the plugin is listed, update `version` and `source.sha` of its entry in their `plugins/external.json` with a pull
  request. Read their [CONTRIBUTING](https://github.com/github/awesome-copilot/blob/main/CONTRIBUTING.md) first.
- While the issue is open, editing it runs their checks again. A rejected issue is final and needs a new submission.
- They review a listed plugin again after six months.

## Install from GitHub

Works without any catalog, for Claude Code and VS Code. The commands and the VS Code link are in the
[plugin's README](../../plugin/README.md#install). Two things break it:

- **Long paths.** Installing clones this repository deep into the user's profile, and Git on Windows refuses a path over
  260 characters. The PR build fails on a tracked path longer than 145 characters.
- **Renaming** the repository, the `plugin/` folder, the marketplace (`pillaro` in `.claude-plugin/marketplace.json`) or
  the plugin.

## ➡️ Related documents

- [AI instructions for solutions](../../ai/README.md) - the sources and how `ai-sync` ships them
- [Versioning](../versioning.md#agent-plugin) - the plugin's version and the release flow
- [Template packaging](./template-packaging.md) - the project templates, which carry the same instructions
