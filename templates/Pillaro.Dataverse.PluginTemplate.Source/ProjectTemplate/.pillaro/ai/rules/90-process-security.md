<!-- Managed by pillaro-dv ai-sync (Pillaro Dataverse Plugin Framework). Do not edit: the next sync overwrites this file. Your own rules belong in AGENTS.md, outside the managed block. -->

# Process and Security

> [!IMPORTANT]
> Read [`AGENTS.md`](../../../AGENTS.md) first. This file is one entry in its rule catalog.

| ID | Rule | Source |
|---|---|---|
| PF-PROC-001 | PRs target `develop`, never `main`. Branch naming: `feature/` \| `bugfix/` \| `docs/`. | [CONTRIBUTING.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/CONTRIBUTING.md) |
| PF-PROC-002 | A behavior change gets an entry in `CHANGELOG.md`. | [CHANGELOG.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/CHANGELOG.md), [versioning.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/versioning.md) |
| PF-PROC-003 | A public API change needs a versioning-impact check. | [versioning.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/versioning.md) |
| PF-PROC-004 | NEVER commit a connection string, a secret, or `key.snk` content. Use user-secrets locally. A `key.snk` that is already in the repository (the template ships one) is the team's decision: leave it, and do not report it. | [testing.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/tests/testing.md), [SECURITY.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/SECURITY.md) |
| PF-PROC-005 | AI deploys ONLY to the dev environment the team named in `expectedEnvironmentUrl`, and ONLY with `deploy --require-expected-environment`. NEVER to test, UAT or production — those go through the team's own pipeline. | [deployment-plugins.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/deployment-plugins.md) |
| PF-PROC-006 | Do not discuss vulnerabilities in a public issue. | [SECURITY.md](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/SECURITY.md) |

## Why PF-PROC-005 is a hard boundary, not a style preference

`deploy` writes the plugin assembly and its registration into whatever environment the connection
string points at, and the connection string comes from a variable you cannot see. The committed
`expectedEnvironmentUrl` is what tells dev from production:

- **The team sets it, once.** It is their permission to deploy there. An empty value means no
  deployment by AI — on a dev environment several people share, that can be a deliberate choice,
  because a deployment replaces the assembly a colleague deployed from another branch.
- **`--require-expected-environment` enforces it.** With the flag, `deploy` stops before it writes
  anything when the value is missing or the connection points elsewhere. A CLI too old to know the
  flag refuses the command. The wrapper scripts do not pass it, so call the CLI as
  [`.pillaro/ai/verify.md`](../verify.md) shows.
- **Never make the check pass.** Do not change the URL, the profile or the connection to get past a
  refusal; report it. Write the URL only when the user gave it to you as the dev environment, or to
  copy it between the deployment and the test settings.
- **Check offline first.** Run `manifest` and `validate`, and compare the manifest with the plan, before
  every deployment.

## ➡️ Related

- [CONTRIBUTING](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/CONTRIBUTING.md)
- [Deployment Plugins](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/plugins/deployment-plugins.md)
- [SECURITY](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/docs/SECURITY.md)
