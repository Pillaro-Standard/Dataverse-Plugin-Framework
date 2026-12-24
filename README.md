# Pillaro Dataverse Plugin Framework

[![NuGet - Framework](https://img.shields.io/badge/NuGet-Pillaro.Dataverse.PluginFramework-blue?logo=nuget)](https://www.nuget.org/packages/Pillaro.Dataverse.PluginFramework)
[![NuGet - Testing](https://img.shields.io/badge/NuGet-Pillaro.Dataverse.PluginFramework.Testing-blue?logo=nuget)](https://www.nuget.org/packages/Pillaro.Dataverse.PluginFramework.Testing)

[![Template - Visual Studio VSIX](https://img.shields.io/badge/Template-Visual%20Studio%20VSIX-blue?logo=visualstudio)](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate)
[![Template - dotnet new](https://img.shields.io/badge/Template-dotnet%20new-blue?logo=visualstudiocode)](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew)

[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://github.com/Pillaro-Standard/Dataverse-Plugin-Framework/blob/main/LICENSE)

Open-source framework for building scalable, testable Microsoft Dataverse and Dynamics 365
plug-ins in C#. Task-based structure, plug-in step registration defined in code, deterministic
deployment without duplicate steps. Ships with [AI instructions](#build-with-ai) for Claude Code,
GitHub Copilot and Codex. Licensed under Apache-2.0 and free for commercial use.


## Overview

Pillaro Framework provides a structured and production-proven approach to developing Dataverse plugins using C#.

It introduces a task-based execution model with explicit validation and execution phases, together with a precise deployment model for plugin assemblies, plugin steps, images, filtering attributes, and related registration metadata.

This enables:

- predictable and deterministic behavior
- exact and repeatable plugin deployment
- plugin step synchronization without accidental duplicates
- strict separation of concerns
- fully testable plugin logic
- long-term maintainability at scale

The framework is designed for real-world production environments and long-term solution sustainability.

## Build with AI

Every solution can carry the framework's instructions for **Claude Code, GitHub Copilot and Codex**, in
the version of the framework it uses:

1. **You describe** the requirements in plain language.
2. **`dataverse-plugin-plan`** turns them into a plan of plugins, tasks, steps and tests. You approve it.
3. **`dataverse-plugin-build`** writes the tests and the code, deploys to your dev environment and runs
   the tests there. It refuses to deploy anywhere but the environment you named.

A solution created with `dotnet new` has the instructions from the start. In any other solution on
framework 1.3.0 or newer, run `Tools\AI\SyncAiInstructions.bat` in the `Logic` project.

**[Build plugins with AI](docs/ai/README.md)** is the full guide.

You can also install the same skills as a [plugin](plugin/README.md), which creates the solution for you too. In
VS Code with GitHub Copilot, [install it here](https://vscode.dev/redirect?url=vscode%3A%2F%2Fchat-plugin%2Finstall%3Fsource%3DPillaro-Standard%252FDataverse-Plugin-Framework%26plugin%3Ddataverse-plugin-framework). In Claude Code:

```text
/plugin install dataverse-plugin-framework --marketplace Pillaro-Standard/Dataverse-Plugin-Framework
```

## Start a New Solution

Choose one of the official template packages, [dotnet new](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) or [Visual Studio VSIX](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate), when you want to start a new Dataverse plugin solution quickly:

| Template | Best for | Recommendation |
| --- | --- | --- |
| [dotnet new template](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew) | CLI workflows, VS Code, and Visual Studio | Recommended default |
| [Visual Studio VSIX template](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate) | Visual Studio installable template and Marketplace visibility | Use when you want the Visual Studio extension experience |

The shared template source lives in `templates/Pillaro.Dataverse.PluginTemplate.Source/ProjectTemplate`, so both delivery formats generate the same starter solution structure.

If you are choosing one for a new project, start with the [dotnet new template](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew). Keep the [VSIX template](https://marketplace.visualstudio.com/items?itemName=Pillaro.PillaroDataversePluginVisualStudioTemplate) for Visual Studio distribution and store presence.

### Install the [dotnet new template](https://www.nuget.org/packages/Pillaro.Dataverse.PluginTemplate.DotNetNew)

Install the template from NuGet.org:

```powershell
dotnet new install Pillaro.Dataverse.PluginTemplate.DotNetNew
```

After installation, create a new solution with:

```powershell
dotnet new pillaro-dataverse-plugin-dotnet -n MySolution
```

The generated solution works well in both Visual Studio Code and Visual Studio, so you can use the same template regardless of whether you prefer CLI-first or IDE-first workflows.


## Requirements

- **Target frameworks**: `net462` for plugin assemblies (required by the Dataverse plugin sandbox) and `net8.0` for client-side code, tooling, and tests.
- **Dataverse SDK**: `Microsoft.CrmSdk.CoreAssemblies` 9.0.2.60 and `Microsoft.PowerPlatform.Dataverse.Client` 1.2.10.


## Proven in Production

✅ **Production Ready**

The framework is production-proven, actively used in enterprise environments.

**First production adopter:**

<p align="left">
  <a href="https://www.seyfor.com/?utm_source=pillaro_github&utm_medium=partner_referral&utm_campaign=dataverse_plugin_framework&utm_content=seyfor_logo">
    <img src="docs/assets/seyfor-logo.png" alt="Seyfor" height="60"/>
  </a>
</p>

Seyfor has successfully implemented and deployed the framework in their enterprise Dynamics 365 and Power Platform solutions, validating its real-world readiness, reliability, and enterprise-grade quality.

---

## What Problem It Solves

Standard plugin development often leads to:

- large, hard-to-maintain classes
- mixed validation and execution logic
- multiple responsibilities in a single class
- lack of testability
- duplicated patterns across projects
- manual or inconsistent plugin registration
- duplicate plugin steps after repeated deployments
- deployment that is hard to reproduce across environments

This framework introduces a consistent structure:

- each functionality = single task
- validation is separated from execution
- behavior is deterministic and explicit
- plugin registration metadata is defined in code
- deployment can precisely create or update the intended Dataverse plugin components
- generated early-bound entity classes can be created from Dataverse metadata using Power Platform CLI tooling
- built-in testing support
- built-in diagnostic logging

---

## Key Features

### Task-Based Architecture

Each plugin is composed of independent tasks:

- single responsibility
- explicit validation
- isolated execution
- explicitly testable units (one task = one testable component)

---

### Validation Model

- fluent validation defined per task with clear and explicit rules
- fail-fast validation that prevents execution of invalid tasks while allowing the pipeline to continue
- consistent handling of validation and execution errors with clear and traceable outcomes
- automatic logging of validation failures with detailed reasons

---

### Exact Plugin Deployment

The framework treats plugin deployment as a repeatable engineering process, not a manual registration exercise.

Plugin registration metadata is defined in code and used by the deployment tooling to synchronize Dataverse plugin assemblies, steps, filtering attributes, images, rank, configuration, and solution membership with high precision.

This solves one of the most common operational problems in Dataverse plugin delivery:

- deployments are deterministic and repeatable
- plugin steps are created or updated intentionally
- duplicate plugin steps are avoided
- registration metadata stays close to the plugin implementation
- local developer deployment and automated DevOps deployment use the same source of truth

Developers can deploy from the generated local tooling during implementation, while teams can run the same deployment process from Azure DevOps pipelines or any other DevOps automation capable of building the plugin assembly and executing the deployment script.

See [Plugin Registration API](docs/plugins/plugin-registration-api.md) and [Deployment Plugins](docs/plugins/deployment-plugins.md) for the registration and deployment workflow.

---

### Early-Bound Entity Generation

The framework package also prepares generated tooling for early-bound entity generation in consuming plugin projects.

After rebuilding the plugin project, the package creates `Tools/EarlyBound/` with:

- `EarlyBoundSettings.json` for selecting entities, messages, namespace, and generation options
- `GenerateEarlyBound.bat` as the local wrapper around Power Platform CLI `pac modelbuilder`
- a generated README that explains the local tool files

This helps teams generate strongly typed Dataverse classes, field constants, and optional message classes directly from environment metadata. Those generated types can then be used in task code and in the registration API for typed filtering attributes and images.

See [Early-Bound Entity Generation](docs/plugins/early-bound-generation.md) for the full workflow.

---

### Runtime Configuration

- configuration stored in Dataverse entity
- dynamically affects plugin behavior
- no redeployment required
- cached for performance optimization

---

### Autonumbering

- configurable sequences
- parent-based numbering
- concurrency-safe generation

---

### Diagnostic Logging

Comprehensive logging integrated throughout the execution pipeline:

- tracks full execution flow across all plugins and tasks
- records detailed diagnostic information with context data
- measures execution time and performance metrics
- tracks execution depth to detect excessive nesting
- provides a logging console for tasks to write structured runtime messages

This significantly simplifies debugging and troubleshooting:

- understand what code was executed and why
- trace step-by-step execution with input and context data
- identify performance bottlenecks
- detect excessive plugin nesting
- in most cases eliminates the need for complex plugin debugging

---

### Testing Support

The framework includes a built-in testing foundation designed for functional testing.

- tests are executed against a real Dataverse environment
- verifies full plugin behavior, not just isolated units
- ensures plugins work together correctly and do not interfere with each other

The testing infrastructure:

- automatically creates required test data
- ensures isolation between test runs
- cleans up all data after execution

This allows reliable validation of real-world behavior in a controlled environment.

#### Continuous Testing

All tests are automatically executed nightly against a live Dataverse environment, ensuring continuous quality assurance and early detection of integration issues.

See [CI/CD Pipelines](docs/ci-cd-pipelines.md) for details about automated testing infrastructure.


## Architecture (Simplified)

The framework extends the standard Dataverse plugin SDK with a structured execution pipeline.

Each plugin is composed of independent tasks that follow a consistent lifecycle:

~~~
Plugin
  ↓
Task
  ├─ Validation
  └─ Execution
~~~

---

### Plugin Layer

The plugin acts as an entry point and orchestrates execution.

Responsibilities:

- receives Dataverse execution context
- initializes framework services
- executes registered tasks in a defined order
- manages execution pipeline and flow
- handles logging and diagnostics

---

### Task Layer

Tasks represent isolated units of functionality.

Each task:

- has a single responsibility
- is independently testable
- follows a consistent lifecycle (validation → execution)
- operates within a controlled execution context

---

### Validation

Validation is executed before any business logic.

- implemented using a fluent validation model
- ensures all required conditions are met
- prevents invalid state from reaching execution
- prevents execution of the current task if validation fails, while allowing the pipeline to continue processing remaining tasks

---

### Execution

Execution contains the actual business logic.

- runs only if validation passes
- operates on validated and prepared data
- produces deterministic and predictable results
- does not contain validation logic

---

### Logging and Diagnostics

The framework implements a multi-layer logging architecture:

**Pipeline-level logging:**
- automatic tracking of plugin and task execution flow
- performance metrics collection (execution time, depth)
- correlation of operations across the entire pipeline
- detection of circular dependencies and excessive nesting

**Task-level logging console:**
- tasks can write structured diagnostic messages
- messages include execution context and input data
- enables step-by-step tracing of business logic
- supports debugging without attaching to plugin process

**Benefits:**
- understand exactly what was executed and why
- identify performance bottlenecks with precise metrics
- troubleshoot issues using log analysis instead of complex debugging sessions

---

### Runtime Configuration

Configuration is loaded dynamically from Dataverse.

- affects behavior without redeployment
- shared across plugins and tasks
- enables environment-specific behavior
- cached to ensure minimal performance impact
- allows safe runtime adjustments of logic

---

## Getting Started

Start with the implementation guide:

- [Getting Started](docs/plugins/getting-started.md)
- [Plugin Registration API](docs/plugins/plugin-registration-api.md)
- [Deployment Plugins](docs/plugins/deployment-plugins.md)
- [Early-Bound Entity Generation](docs/plugins/early-bound-generation.md)
- [Build plugins with AI](docs/ai/README.md)

---

## Repository Structure

~~~
/src        → framework source code
/tests      → test projects
/examples   → sample implementations
/docs       → documentation
/templates  → project templates (dotnet new, Visual Studio)
/tools      → deployment CLI
/ai         → sources of the AI instructions for your solution
/plugin     → Claude Code plugin
~~~

---

## Key Principles

- clear separation between validating conditions and executing business logic
- small, focused units of functionality with a single responsibility
- predictable and deterministic behavior in every execution
- explicit and transparent execution flow
- consistent structure across all plugins and tasks
- design focused on long-term maintainability and scalability

---

## AI-Ready Standard

The framework is part of the Pillaro delivery standards, designed to support the entire development lifecycle.

The architecture is intentionally structured to be understandable by both developers and AI-driven tools and agents.

Key principles:

- functionality is decomposed into clearly defined tasks
- tasks can be identified already during the analysis phase
- each task represents a predictable and isolated unit of behavior

This enables:

- direct mapping between analysis and implementation
- scalable development using AI-assisted workflows
- consistent structure across projects

A consultant can describe the requirements in plain language; the agent turns them into a plan of
plugins, tasks and tests for review, writes the tests first, and then the implementation — see
[Analysis → Plugin → Task Workflow](./docs/ai/analysis-workflow.md).

---

### AI Feedback Loop

Diagnostic logging and testing provide structured feedback for automated systems.

- logs contain detailed execution flow and context data
- programmatic tests validate real behavior in the environment
- failures include enough information to identify root causes

This allows:

- more accurate issue detection
- better automated code suggestions
- iterative improvement of solutions

The long-term goal is to support semi-autonomous or autonomous development workflows, where:

- AI systems generate and refine implementations
- developers focus on architecture, validation, and review

---

## Support & Partnership

Need help with implementation, extended support, or business collaboration?

Visit [www.pillaro.cz](https://www.pillaro.cz?utm_source=github&utm_medium=referral&utm_campaign=dataverse_plugin_framework&utm_content=repository_link) to get in touch with us.

We offer:

- implementation consulting and guidance
- extended technical support
- business partnership opportunities
- custom development and integration services

## Need help?

If you need help with implementation, deployment, configuration, plugin registration, or getting the framework running in your environment, feel free to contact us.

We provide practical support for teams adopting the Pillaro Dataverse Plugin Framework in real Dataverse / Dynamics 365 / Power Platform projects.

[Contact Pillaro](https://www.pillaro.cz/?utm_source=github&utm_medium=readme&utm_campaign=dataverse_plugin_framework&utm_content=root_readme_implementation_support)


## Articles

- [Why Dataverse Plug-in Steps Drift — and Why Stable IDs Fix It](https://dev.to/mucha/why-dataverse-plug-in-steps-drift-and-why-stable-ids-fix-it-eah) - why duplicate plugin steps appear after redeployment, and how declaring step identity in code makes deployment deterministic.
- [Moving from spkl to Pillaro: A Practical Migration Guide for Dataverse Plugins](https://dev.to/mucha/moving-from-spkl-to-pillaro-a-practical-migration-guide-for-dataverse-plugins-2aa6) - what Pillaro can replace in an existing spkl-based plugin project, what it deliberately does not try to replace, and how to migrate incrementally.


## License

Licensed under the [Apache License, Version 2.0](LICENSE).

You may use, modify, and distribute the framework, including in commercial projects and paid
client deliverables, free of charge. Apache-2.0 includes an explicit patent grant and requires
that copyright and NOTICE attributions be preserved in redistributions.

The names "Pillaro" and "Pillaro Dataverse Plugin Framework" are not covered by the
Apache-2.0 grant — see [TRADEMARK.md](TRADEMARK.md).

Attribution is appreciated but not required beyond what Apache-2.0 mandates. If you find the
framework useful, a mention in your technical documentation or a public reference helps others
discover it.
