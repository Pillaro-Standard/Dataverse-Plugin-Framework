# Verification — exact commands

> [!IMPORTANT]
> Read [`AGENTS.md`](../../AGENTS.md) first. This file gives literal commands, not descriptions —
> "run the build" is not enough for an agent to act on reliably, especially on the Windows/MSBuild
> stack this framework targets.

Solutions come in two project formats:

- **A solution built from the template** (`dotnet new` or the VS template) — SDK-style `net462`
  projects. `dotnet build` works directly.
- **An older solution in the legacy (non-SDK) format** — like the framework's own `/examples`.
  `dotnet build` does not reliably build these projects; use `MSBuild.exe` from a Visual Studio
  install.

If you don't know which one you're in, check the first line of the `.csproj`:
`<Project Sdk="Microsoft.NET.Sdk">` → SDK-style, `dotnet build` works.
`<Project ToolsVersion="15.0" ...>` → legacy format, use MSBuild.

---

## Fast loop — a solution built from the template

Build all three projects — `Plugins` produces the merged DLL the CLI reads, and the test project
must compile too. Stop at the first non-zero exit code:

```powershell
dotnet build "path\to\YourSolution.Logic\YourSolution.Logic.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Logic build failed.' }
dotnet build "path\to\YourSolution.Plugins\YourSolution.Plugins.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Plugins build failed.' }
dotnet build "path\to\YourSolution.Tests\YourSolution.Tests.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Tests build failed.' }
```

Zero warnings, zero errors (PF-BUILD-001). A warning is a stop, not a note — see
[`docs/ai/rules/80-build-quality.md`](./rules/80-build-quality.md).

Then the offline registration gate (no Dataverse connection needed), with the CLI bundled in the
framework package — the `$cliDll` line of `Plugins\Tools\Deployment\DeployPlugins.ps1` holds its
path. Run `manifest` on the DLL you have just built, never on one left from an earlier build:

```powershell
$cliDll = (Select-String -Path "path\to\YourSolution.Plugins\Tools\Deployment\DeployPlugins.ps1" -Pattern "^\`$cliDll = '(.+)'").Matches[0].Groups[1].Value
dotnet $cliDll --help
dotnet $cliDll manifest --assembly "path\to\YourSolution.Plugins\bin\Release\YourSolution.Plugins.dll" --output artifacts/plugin-manifest.json
if ($LASTEXITCODE -ne 0) { throw "manifest failed with exit code $LASTEXITCODE." }
dotnet $cliDll validate --manifest artifacts/plugin-manifest.json
if ($LASTEXITCODE -ne 0) { throw "validate failed with exit code $LASTEXITCODE." }
```

`manifest` and `validate` ship from framework 1.3.0. If `--help` lists only
`deploy`, skip them and say so in your report; `deploy` runs the same validation before it writes
anything. Template projects put build output directly in `bin\Release\` (no `net462` subfolder).

Exit code `0` on both commands is the only acceptable result. `manifest` exits `1`/`3` on a missing
assembly or validation errors baked into the manifest; `validate` exits `2` for a missing file, `3`
for validation failures. Treat any non-zero exit code as a hard stop — read the printed errors, they
name the specific rule violated (see [`docs/ai/rules/60-registration.md`](./rules/60-registration.md)).

**Last, compare the manifest with the approved plan.** `validate` proves the registration is well
formed, not that it is the intended one: a step the plan asks for but nobody declared, a missing
image, or a filter left out all validate cleanly. For each step in the plan's `registration:` block,
find it in `artifacts/plugin-manifest.json` — entity, message, stage, mode, filtering attributes,
images — and check that each task's `RegisterTask<T>(...)` messages have a step each (PF-REG-001).

## Fast loop — a legacy-format solution

Locate MSBuild once per session (no need to open Visual Studio):

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe"
```

Build the solution (quote the path if the file name has spaces):

```powershell
& $msbuild "YourSolution.sln" /t:Build /p:Configuration=Release /m
```

Build `Logic` and `Plugins` **in that order** if building a single project instead of the whole
solution — `Plugins` references `Logic`'s output.

If a `dotnet build`/`dotnet test` was ever run against legacy projects, their restore state in
`obj/` is left incompatible with MSBuild (`Your project file doesn't list 'win' as a
"RuntimeIdentifier"`). Recover with `& $msbuild "YourSolution.sln" /t:Restore`, then build again.

<!-- pillaro:framework-only -->
## Framework repository only

The framework's own solution is `Dataverse Plugin Framework.sln` (legacy format for `/examples`).
To check PF-BUILD-001 explicitly on a change (measured safe for this solution — see the F3-02 entry
in [ai-readiness-fix-plan.md](./ai-readiness-fix-plan.md)):

```powershell
& $msbuild "Dataverse Plugin Framework.sln" /t:Rebuild /p:Configuration=Release /p:TreatWarningsAsErrors=true
```

### CLI and framework unit/offline tests

```powershell
dotnet build "tests\Pillaro.Dataverse.PluginFramework.Tests\Pillaro.Dataverse.PluginFramework.Tests.csproj" -c Debug
dotnet test "tests\Pillaro.Dataverse.PluginFramework.Tests\Pillaro.Dataverse.PluginFramework.Tests.csproj" -c Debug --filter "FullyQualifiedName~PluginCommands"
```

`PluginCommands` tests (manifest/validate/router, discovery, registration diff calculation) run
offline — no live connection required. Do not widen the filter to the full suite unless you also
intend to run the slow loop below.
<!-- /pillaro:framework-only -->

## Generate early-bound types

Only when the approved plan lists a missing type (PF-DATA-007). Add the entity to `entityNamesFilter` in
`Tools\EarlyBound\EarlyBoundSettings.json`, then, in the `Logic` project folder:

```powershell
pac modelbuilder build --outdirectory "EarlyBound" --settingsTemplateFile "Tools\EarlyBound\EarlyBoundSettings.json" --environment "<the expectedEnvironmentUrl value>"
if ($LASTEXITCODE -ne 0) { throw "pac modelbuilder failed with exit code $LASTEXITCODE." }
```

Use this command, not `GenerateEarlyBound.bat`: the script reads whichever environment `pac` has active.
`pac` prints `Found unknown argument /ENVIRONMENT.` and still honors the option; the line
`Connected to...` names the environment it read.
`pac` only reads metadata here. It uses the user's sign-in; if there is none, ask the user to run
`pac auth create`. Afterwards `git diff --stat` shows whether types of other entities changed too — that
means the environment's schema moved on; report it.

## Deploy to dev

Only as PF-PROC-005 allows ([`90-process-security.md`](./rules/90-process-security.md)): to the environment in
`profiles.<profile>.expectedEnvironmentUrl` of the `Plugins` project's `PillaroSettings.json`, after the fast
loop passed. Build the configuration the profile points at (`debug` → `bin/Debug`), then call the CLI
directly — `$cliDll` as in the fast loop:

```powershell
dotnet build "path\to\YourSolution.Plugins\YourSolution.Plugins.csproj" -c Debug
if ($LASTEXITCODE -ne 0) { throw 'Plugins build failed.' }
dotnet $cliDll deploy --settings "path\to\YourSolution.Plugins\PillaroSettings.json" --profile debug --require-expected-environment
if ($LASTEXITCODE -ne 0) { throw "deploy failed with exit code $LASTEXITCODE." }
```

| Exit code | Meaning |
|---|---|
| `0` | deployed; the output names the environment |
| `1` | failed while deploying, or the connection reached another environment than expected — read the message |
| `2` | `--require-expected-environment` is unknown: the framework is older than 1.3.0. Do not deploy without it; report it |
| `3` | nothing was deployed: no expected environment, a connection to another one, a missing DLL, solution name or connection string |
| `4` | the registration is invalid; run `validate` |

Dataverse needs a moment before new or changed steps run. If the first test run right after a deployment
fails exactly as if the change were not there, run the tests once more before you look for a fault in the
code.

The connection string is in the environment variable the settings name (`DV_CONN` by default). Check only
that it is set — `[bool]$env:DV_CONN` — and never print it.

## Slow loop — integration tests against a live dev environment

Only if PF-ENV-001..007 (see [`docs/ai/rules/70-testing.md`](./rules/70-testing.md)) are satisfied —
in particular, only against a dedicated dev environment.

```powershell
dotnet test "path\to\YourSolution.Tests\YourSolution.Tests.csproj" -c Debug --filter "FullyQualifiedName~YourNewTaskName"
```

- `TestFixture` verifies the connected environment's host against `ExpectedEnvironmentUrl`
  (PF-ENV-006) and throws before any test body runs if they don't match. That exception means the
  connection string points somewhere unexpected — stop and tell a human, do not work around it.
- A red test before implementation is expected and correct (TDD loop, see `AGENTS.md`). A red test
  that stays red after implementation is fixed by fixing the task, never by editing the test
  (PF-ENV-007).

## What is not verified without a deployment

The fast loop proves the code compiles and the registration metadata is internally valid; it does not
prove the plugin is registered or works in any environment. That proof is the slow loop after a
deployment. When you could not deploy — no expected environment, no connection — say in the report that
the behavior is not verified, never that the task is done.

## ➡️ Related

- [AGENTS.md](../../AGENTS.md)
- [Rule catalog](./rules/)
- [CONTRIBUTING](../CONTRIBUTING.md)
