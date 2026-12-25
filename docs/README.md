# Pillaro Dataverse Plugin Framework — Documentation

> [!IMPORTANT]
> The root [README](../README.md) helps you decide whether the framework is relevant for your solution.
> This documentation section helps you understand how to use it, structure it, test it, and extend it.

> [!NOTE]
> This page is the documentation hub and working structure for the repository.
> Some documents are already available, others are planned and will be added incrementally.

---

## 📖 Table of Contents

| Section                                                    | Description                                                                 |
| ---------------------------------------------------------- | --------------------------------------------------------------------------- |
| 💬 [Questions & Discussions](#-questions--discussions)     | Ask questions, share ideas, and report issues in the repository discussions |
| 🚀 [Plugin Development](#-plugin-development)              | Build and structure Dataverse plugins with the framework                    |
| 🤖 [Build with AI](#-build-with-ai)                        | Let Claude Code, GitHub Copilot or Codex plan, build and test plugins       |
| 🧱 [Generated Tooling](#-generated-tooling)                | Use package-generated local tools for ILMerge, deployment, and early-bound generation |
| 🧩 [Project Templates](#-project-templates)                | Start new solutions with the recommended [dotnet new](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) or [Visual Studio VSIX](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate) template |
| 🚚 [Deployment Plugins](#-deployment-plugins)              | Deploy plugins precisely, repeatably, and without accidental duplicates      |
| 📱 [Model-Driven Application](#-model-driven-application)  | Pillaro Plugin Framework for runtime management and diagnostics             |
| 🧪 [Test Development](#-test-development)                  | Build and run programmatic tests against Dataverse                          |
| 📦 [Release and Versioning](#-release-and-versioning)      | Release and versioning information                                          |
| ⚠️ [Known Limitations](#-known-limitations)                | Technical constraints and compatibility notes                               |
| 🤝 [Contributing](#-contributing)                          | Repository policies and contribution entry points                           |
| 🗺️ [Recommended Reading Path](#-recommended-reading-path) | Suggested reading order by goal                                             |

---

## 💬 Questions & Discussions

👉 https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/discussions

- ❓ Questions → Q&A
- 💡 Ideas → Ideas
- 🐛 Bugs → Issues

---

## 🚀 Plugin Development

Use this section when you are building Dataverse plugins with the framework.

### Plugin Start

| Document | Description | Status |
|---|---|---|
| [Getting Started](./plugins/getting-started.md) | First setup, first plugin, and first deployable assembly | ✅ |

### Plugin Core Concepts

| Document | Description | Status |
|---|---|---|
| [Architecture](./plugins/architecture.md) | High-level plugin architecture and project structure | ✅ |
| [Plugin Model](./plugins/plugin-model.md) | Plugin responsibilities and registration approach | ✅ |
| [Plugin Registration API](./plugins/plugin-registration-api.md) | Fluent static registration metadata API | ✅ |
| [Task Model](./plugins/task-model.md) | Task lifecycle, structure, and responsibilities | ✅ |
| [Validation Model](./plugins/validation.md) | Validation flow and validation chain design | ✅ |
| [Execution Pipeline](./plugins/execution-pipeline.md) | Plugin execution flow and task orchestration | ✅ |

### Plugin Data Access

| Document | Description | Status |
|---|---|---|
| [Data Access](./plugins/data-access.md) | Working with Dataverse data in plugin runtime | ✅ |
| [DataService](./plugins/data-service.md) | Framework data layer, query model, and related helpers | ✅ |

### Modules

| Document | Description | Status |
|---|---|---|
| [Runtime Configuration](./plugins/configuration.md) | Settings and runtime behavior configuration | ✅ |
| [Autonumbering](./plugins/autonumbering.md) | Number sequence generation and related patterns | ✅ |
| [Logging](./plugins/logging.md) | Runtime logging and diagnostics | ✅ |
| [Error Handling](./plugins/error-handling.md) | Exceptions, validation failures, and runtime behavior | ✅ |

---

## 🤖 Build with AI

Use this section when you want an AI agent to turn requirements into tested plugins.

| Document | Description | Status |
|---|---|---|
| [Build plugins with AI](./ai/README.md) | Get the instructions into your solution, set up the dev environment, plan and build | ✅ |
| [Analysis → Plugin → Task Workflow](./ai/analysis-workflow.md) | How a plain-language requirement becomes a plan of plugins, tasks and tests | ✅ |
| [Rule catalog](./ai/rules/) | The rules the agents follow, with stable IDs | ✅ |
| [Verification commands](./ai/verify.md) | Exact commands for build, registration checks, deployment and tests | ✅ |

---

## 🧱 Generated Tooling

The framework package creates local tooling in consuming plugin projects after rebuild. These tools help developers keep repeatable project operations close to the plugin source code.

Generated tooling covers four areas:

- `Tools/ILMerge/` - prepared merge tooling and post-build action templates for producing one deployable Dataverse plugin assembly
- `Tools/Deployment/` - deployment wrappers for publishing the plugin assembly and synchronizing registration metadata
- `Tools/EarlyBound/` - Power Platform CLI wrapper and settings for generating strongly typed Dataverse entity classes
- `Tools/AI/` - script that writes the AI instructions into the solution root

| Document | Description | Status |
|---|---|---|
| [ILMerge Post-Build Tooling](./plugins/getting-started.md#61-choose-the-correct-ilmerge-post-build-action) | Prepare the final single plugin assembly required by Dataverse deployment | ✅ |
| [Early-Bound Entity Generation](./plugins/early-bound-generation.md) | Generate strongly typed Dataverse entity classes using Power Platform CLI | ✅ |
| [Deployment Plugins](./plugins/deployment-plugins.md) | Deploy plugin assemblies and synchronize registration metadata | ✅ |

---

## 🧩 Project Templates

Use one of the official template packages, [dotnet new](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) or [Visual Studio VSIX](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate), when you want to start a new solution quickly.

| Document | Description | Recommendation |
|---|---|---|
| [dotnet new template](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) | CLI-oriented template package for VS Code, Visual Studio, and command-line workflows | ✅ Recommended default |
| [Visual Studio VSIX template](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate) | Installable Visual Studio template package with Marketplace-oriented delivery | Use when you need the VSIX experience |

The shared generated-project source lives in `templates/Pillaro.Dataverse.PluginTemplate.Source/ProjectTemplate`, so both delivery formats stay aligned.

---

## 🚚 Deployment Plugins

Use this section when you need to deploy Dataverse plugin assemblies and plugin registration metadata in an exact, repeatable way.

The framework deployment process uses registration metadata defined in code as the source of truth. It is designed to create or update the intended plugin assemblies, plugin steps, filtering attributes, images, and related registration metadata without accidental duplicates.

Developers can run the generated deployment tooling locally, and teams can use the same process from Azure DevOps pipelines or other DevOps automation.

| Document | Description | Status |
|---|---|---|
| [Deployment Plugins](./plugins/deployment-plugins.md) | Main deployment guide for exact local and automated plugin deployment | ✅ |

> [!NOTE]
> The plugin deployment flow is intentionally separated from plugin development.
> Development documentation explains how to build plugin code; this chapter explains how the built assembly and registration metadata get deployed precisely and repeatably.

---

## 📱 Model-Driven Application

Use this section to learn about the Pillaro Plugin Framework included with the framework.

| Document | Description | Status |
|---|---|---|
| [Model-Driven Application](./solution/model-driven-application.md) | Pillaro Plugin Framework overview, features, and installation guide | ✅ |

---

## 🧪 Test Development

Use this section when you are building programmatic tests for Dataverse solutions.

### Test Start

| Document | Description | Status |
|---|---|---|
| [Testing Overview](./tests/testing.md) | Entry point for test setup and test usage | ✅ |

### Test Core Concepts

| Document | Description | Status |
|---|---|---|
| [Test Architecture](./tests/test-architecture.md) | Structure of the testing project and main building blocks | ✅ |
| [Test Execution Flow](./tests/test-execution-flow.md) | How test setup, execution, assertion, and cleanup work | ✅ |
| [Test Data Lifecycle](./tests/test-data-lifecycle.md) | Creating, using, and removing test data safely | ✅ |

### Test Data Access

| Document | Description | Status |
|---|---|---|
| [Test Data Access](./tests/data-access.md) | Working with Dataverse through the testing stack | ✅ |

> [!NOTE]
> The testing part of the repository is intentionally separate from plugin development.
> You should be able to understand and use the testing stack without mixing it with plugin implementation details.

---

## 📦 Release and Versioning

Use this section when you need release and versioning information for the framework-based solution.

| Document | Description | Status |
|---|---|---|
| [Versioning](./versioning.md) | Versioning strategy and release model | ✅ |
| [Changelog](../CHANGELOG.md) | Release notes and change history | ✅ |
| [CI/CD Pipelines](./ci-cd-pipelines.md) | Automated testing, building, and packaging | ✅ |
| [AppSource Submission](./marketplace-appsource.md) | Publishing the framework to Microsoft AppSource | ✅ |

---

## ⚠️ Known Limitations

Use this section to understand current technical limits and compatibility constraints.

| Document | Description | Status |
|---|---|---|
| [Known Limitations](./limitations.md) | Framework-specific constraints and compatibility notes | ✅ |

---

## 🤝 Contributing

Repository-level policies and contribution guidance.

| Document | Description | Status |
|---|---|---|
| [Contributing](./CONTRIBUTING.md) | Basic contribution process and expectations | ✅ |
| [Template packaging](./contributing/template-packaging.md) | How the project templates are built and delivered | ✅ |
| [Agent plugin and its catalogs](./contributing/agent-plugin.md) | How the plugin for Claude Code and VS Code is changed, tested and listed | ✅ |
| [Security](./SECURITY.md) | Vulnerability reporting and security handling | ✅ |
| [Code of Conduct](./CODE_OF_CONDUCT.md) | Community behavior expectations | ✅ |
| [License](../LICENSE) | Repository license | ✅ |

---

## 🗺️ Recommended Reading Path

### I want to build plugins

1. [Getting Started](./plugins/getting-started.md)
2. [Architecture](./plugins/architecture.md)
3. [Plugin Model](./plugins/plugin-model.md)
4. [Task Model](./plugins/task-model.md)
5. [Validation Model](./plugins/validation.md)
6. [Execution Pipeline](./plugins/execution-pipeline.md)
7. [Data Access](./plugins/data-access.md)
8. [DataService](./plugins/data-service.md)
9. [Early-Bound Entity Generation](./plugins/early-bound-generation.md)

### I want an AI agent to build plugins

1. [Build plugins with AI](./ai/README.md)
2. [Analysis → Plugin → Task Workflow](./ai/analysis-workflow.md)
3. [Deployment Plugins](./plugins/deployment-plugins.md)

### I want to deploy plugins

1. [Deployment Plugins](./plugins/deployment-plugins.md)
2. [Plugin Registration API](./plugins/plugin-registration-api.md)
3. [CI/CD Pipelines](./ci-cd-pipelines.md)

### I want to build tests

1. [Testing Overview](./tests/testing.md)
2. [Test Architecture](./tests/test-architecture.md)
3. [Test Execution Flow](./tests/test-execution-flow.md)
4. [Test Data Access](./tests/data-access.md)

### I want to use the Pillaro Plugin Framework

1. [Model-Driven Application](./solution/model-driven-application.md)
2. [Runtime Configuration](./plugins/configuration.md)
3. [Autonumbering](./plugins/autonumbering.md)
4. [Logging](./plugins/logging.md)

### I want to contribute

1. [Contributing](./CONTRIBUTING.md)
2. [CI/CD Pipelines](./ci-cd-pipelines.md)
3. [Code of Conduct](./CODE_OF_CONDUCT.md)
4. [Security](./SECURITY.md)
5. [License](../LICENSE)

---

**Questions?** Open a [Discussion](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/discussions) or check [Issues](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/issues)

## ➡️ Related documents

- [Getting Started](./plugins/getting-started.md) - Start building Dataverse plugins with the framework.
- [Plugin Registration API](./plugins/plugin-registration-api.md) - Configure plugin registration metadata in code.
- [Early-Bound Entity Generation](./plugins/early-bound-generation.md) - Generate Dataverse entity classes with Power Platform CLI.
- [Deployment Plugins](./plugins/deployment-plugins.md) - Deploy plugin assemblies and plugin steps into Dataverse.
- [Testing Overview](./tests/testing.md) - Build integration tests against Dataverse.
