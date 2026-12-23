# Versioning Strategy

> Versioning model for Pillaro Dataverse Plugin Framework packages and releases.

---

## Overview

The framework uses **Semantic Versioning (SemVer 2.0)** to ensure predictable and transparent versioning across all packages.

All published packages follow the format:

```
MAJOR.MINOR.PATCH[-prerelease]
```

Examples:

* `1.0.0`
* `1.0.1`
* `1.1.0`
* `1.1.0-preview.1`
* `1.1.0-rc.1`

---

## Table of Contents

- [Version Structure](#version-structure)
- [Branch-Based Versioning](#branch-based-versioning)
- [Package Version Alignment](#package-version-alignment)
- [Version Source](#version-source)
- [Release Notes](#release-notes)
- [Version Semantics](#version-semantics)
- [Pre-release Labels](#pre-release-labels)
- [Release Flow](#release-flow)
- [Notes](#notes)
- [Upgrading Between Versions](#upgrading-between-versions)
- [Breaking Changes Policy](#breaking-changes-policy)

---

## Version Structure

### MAJOR

Incremented when breaking changes are introduced.

Typical cases:

* Public API changes that require code updates
* Behavioral changes that break existing implementations

---

### MINOR

Incremented when new features are added in a backward-compatible way.

Typical cases:

* New functionality
* New extension points
* Additional helpers or APIs

---

### PATCH

Incremented for backward-compatible fixes.

Typical cases:

* Bug fixes
* Internal improvements
* Non-breaking refactoring

---

## Branch-Based Versioning

Versioning is aligned with the branching strategy.

### `main`

* Contains **stable releases only**
* No prerelease suffix

Examples:

```
1.0.0
1.0.1
1.1.0
```

---

### `develop`

* Used for active development
* All pull requests target this branch (never `main` directly)
* Produces **preview versions**

Format:

```
{version}-preview.{build}
```

Examples:

```
1.1.0-preview.1
1.1.0-preview.25
```

---

### Release Candidate (optional)

Before merging to `main`, release candidates can be produced.

A release candidate is built from a dedicated release branch created from `develop`:

```
release/{version}-rc
```

Example: `release/1.1.3-rc`.

Format of the produced package version:

```
{version}-rc.{build}
```

Examples:

```
1.1.0-rc.1
1.1.0-rc.2
```

---

### `feature/*`

* Used for development of specific features
* Not intended for public releases

Artifacts may be produced for internal testing only:

Format:

```
{version}-ci.{build}
```

Examples:

```
1.1.0-ci.15
1.1.0-ci.42
```

---

## Package Version Alignment

All framework-related packages share the **same version**.

Examples:

* `Pillaro.Dataverse.PluginFramework` → `1.0.0`
* `Pillaro.Dataverse.PluginFramework.Testing` → `1.0.0`

This ensures:

* consistency across the ecosystem
* easier dependency management
* clearer communication to users

---

## Claude Code Plugin

The Claude Code plugin in `plugin/` has its own version, `version` in
`plugin/.claude-plugin/plugin.json`. Raise it in every change to `plugin/`: users who have the plugin
installed get a change only when that version changes. A framework release alone does not need it.

---

## Version Source

The base version (e.g. `1.1.0`) is defined centrally in the repository.

Location:

* **Main version**: Defined in repository configuration (e.g., `Directory.Build.props` or CI/CD pipeline variables)

The build pipeline is responsible for:

* appending prerelease suffixes based on branch (`preview`, `rc`, `ci`)
* generating and appending build numbers
* ensuring all packages share the same version

> [!NOTE]
> The version number is managed centrally to ensure all framework packages remain aligned.

---

## Release Notes

Release notes are maintained in the central [CHANGELOG.md](../CHANGELOG.md) file.

Each version contains **separate sections per package**.

Example changelog structure:

    ## 1.0.0-rc

    ### Pillaro.Dataverse.PluginFramework
    - Core framework changes

    ### Pillaro.Dataverse.PluginFramework.Testing
    - Testing-specific changes

NuGet package metadata links to the central [CHANGELOG.md](../CHANGELOG.md) file through the branch used to build the package.

Examples:

- stable releases built from `main` link to `main/CHANGELOG.md`
- release candidates built from a release branch link to that release branch
- preview builds built from a development branch link to that development branch

The package metadata should not point to a specific commit for release notes. Keeping the link branch-based allows documentation and changelog clarifications to be updated in the release branch without rebuilding and republishing the package.

---

## Version Semantics

The version number represents a **release of the entire framework ecosystem**, not just a single package.

This means:

* all packages share the same version
* not all packages must change in every release

Example:

    1.0.1

* Framework → no changes
* Testing → bug fix

This approach ensures:

* compatibility across packages
* simplified dependency management
* predictable upgrades

---

## Pre-release Labels

| Label     | Purpose                                    |
| --------- | ------------------------------------------ |
| `preview` | Active development, not final              |
| `rc`      | Release candidate, near final              |
| `ci`      | Internal build, not for public consumption |

---

## Release Flow

Typical release flow:

1. Development happens in feature/fix branches; pull requests always target `develop` (never `main`)
2. Preview versions can be published from `develop` (`preview`)
3. For a release candidate:
   1. Add a `{version}-rc` section to `CHANGELOG.md` in `develop`
   2. Create a `release/{version}-rc` branch from `develop`
   3. Queue the **Packages – Build & Package** pipeline on that branch with `baseVersion = {version}` and `packageType = rc`
4. After the release candidate is validated, merge the release branch to `main`
5. Rename the changelog section to the stable `{version}`, queue the pipeline from `main` with `packageType = release`, and tag the release
6. Stable version is released (no suffix)

### Merging to `main` must use a merge commit

Release pull requests into `main` have to be merged with **Create a merge commit**.
The `Protect main` ruleset allows no other method, on purpose.

A squash or rebase merge produces a commit on `main` that `develop` does not contain,
so the two branches end up sharing no history for anything already released. Every
later merge from `develop` to `main` then conflicts again on each file the previous
release touched, and the conflicts accumulate. A merge commit keeps `develop` an
ancestor of `main`, which is also the precondition for the sync described below.

### `develop` is synced back automatically

The `Release – Sync develop` workflow runs on every merged pull request into
`main`. When `develop` is an ancestor of `main` it fast-forwards `develop` to `main`
using a deploy key, which is a bypass actor on the `Protect develop` ruleset. The push
is never forced, so git itself rejects anything that is not a fast-forward.

When it cannot sync, the workflow **fails** rather than skipping. That is deliberate:
an earlier version only ran when the release pull request came straight from `develop`,
so every release made through an intermediate branch reported "skipped" and the
branches drifted apart for three months unnoticed. If the workflow fails with
`develop is not an ancestor of main`, a pull request into `main` was squashed, rebased,
or pushed directly; merge `develop` into `main` with a merge commit and re-run it.

---

## Notes

* Stable releases are always published from `main`
* Prerelease versions are intended for testing and early adoption
* Feature builds are not part of the public release cycle
* Release notes are stored in [CHANGELOG.md](../CHANGELOG.md)
* Each package includes only its own relevant changes

---

## Upgrading Between Versions

### Stable to Stable

~~~bash
# Upgrade to latest stable
dotnet add package Pillaro.Dataverse.PluginFramework
dotnet add package Pillaro.Dataverse.PluginFramework.Testing
~~~

### Using Prerelease Versions

~~~bash
# Install specific preview
dotnet add package Pillaro.Dataverse.PluginFramework --version 1.1.0-preview.5

# Install latest preview
dotnet add package Pillaro.Dataverse.PluginFramework --prerelease
~~~

> [!WARNING]
> Preview and RC versions are for testing only. Do not use in production.

### Version Compatibility

| Framework Package | Testing Package | Compatible |
|-------------------|----------------|------------|
| 1.0.0 | 1.0.0 | ✅ Yes |
| 1.0.0 | 1.0.1 | ✅ Yes (patch) |
| 1.0.0 | 1.1.0 | ⚠️ Update both |
| 1.0.0 | 2.0.0 | ❌ No (major) |

> [!IMPORTANT]
> Always keep framework and testing packages on the same MAJOR.MINOR version

---

## Breaking Changes Policy

### What Constitutes a Breaking Change

Breaking changes require a **MAJOR version increment**:

- Removing or renaming public types, methods, or properties
- Changing method signatures in public APIs
- Removing or changing behavior of validation rules
- Changes to plugin registration patterns
- Incompatible changes to framework solution schema

### Non-Breaking Changes

The following **do not** require a MAJOR version increment:

- Adding new public types, methods, or properties
- Adding optional parameters with default values
- Internal implementation changes
- Performance improvements
- Documentation updates

### Migration Guides

For MAJOR version upgrades, migration guides are provided in:

- [CHANGELOG.md](../CHANGELOG.md) - What changed
- `docs/migration/` - How to migrate (if significant changes)

> [!IMPORTANT]
> We aim to minimize breaking changes and provide clear migration paths when they are necessary.

## ➡️ Related documents

- [Changelog](../CHANGELOG.md) - Release notes and change history.
- [CI/CD Pipelines](./ci-cd-pipelines.md) - Build and package automation.
- [Contributing](./CONTRIBUTING.md) - Contribution workflow and release expectations.
