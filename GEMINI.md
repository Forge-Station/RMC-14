# RMC-14 Project Context

## Project Overview

**RMC-14** is a multiplayer game project built on the **RobustToolbox** engine (the engine behind Space Station 14). It is a fork inspired by CMSS13 (Colonial Marines) and Space Station 13.

The project follows a strict **Client-Server-Shared** architecture and uses an **Entity Component System (ECS)** pattern. It contains two main content packs:
*   **RMC-14**: The core content.
*   **Forge**: Experimental features (often found in `_Forge` directories).

## Building and Running

### Initial Setup
Before building for the first time, initialize submodules and download the engine:
```bash
python RUN_THIS.py
```

### Build
To build the solution:
```bash
dotnet build
```

### Run
The game consists of two separate processes: the Server and the Client.

**Windows Batch Scripts:**
*   Start Server: `runserver.bat`
*   Start Client: `runclient.bat`

**CLI Commands:**
*   Start Server: `dotnet run --project Content.Server`
*   Start Client: `dotnet run --project Content.Client`

### Testing
*   **Unit Tests:** `dotnet test Content.Tests/Content.Tests.csproj --configuration DebugOpt`
*   **Integration Tests:** `dotnet test Content.IntegrationTests/Content.IntegrationTests.csproj --configuration DebugOpt`
*   **YAML Validation:** `dotnet run --project Content.YAMLLinter`

## Development Conventions

### Architecture

The codebase is split into three main assemblies. **Adhere to these boundaries strictly:**

1.  **`Content.Shared`**: Code shared between Client and Server. Contains Components, Events, and Shared Systems.
    *   *Rule*: Can be referenced by Server and Client. Cannot reference Server or Client.
2.  **`Content.Server`**: Server-authoritative logic, database interactions, and administrative tools.
    *   *Rule*: Can reference Shared. Cannot reference Client.
3.  **`Content.Client`**: Client-side logic, UI, rendering, audio, and input handling.
    *   *Rule*: Can reference Shared. Cannot reference Server.

### Entity Component System (ECS)

*   **Components**: Data containers with *no logic*. Must be marked with `[RegisterComponent]`.
    *   Use `[NetworkedComponent]` and `[AutoGenerateComponentState]` for syncing.
    *   Use `[DataField]` for YAML serialization.
*   **Systems**: Contain all logic. Inherit from `EntitySystem`.
    *   Use `SubscribeLocalEvent<Comp, Event>(Handler)` to react to changes.
    *   Use `[Dependency]` for injection.

### Directory Structure Patterns
*   **RMC-14 Core**: `Content.*/_RMC14/`
*   **Forge (Experimental)**: `Content.*/_Forge/`
*   **Prototypes (YAML)**: `Resources/Prototypes/_RMC14/` and `Resources/Prototypes/_Forge/`
*   **Locale (Text)**: `Resources/Locale/en-US/_RMC14/`

### Code Style
*   **Indentation**: 4 spaces (C#), 2 spaces (YAML).
*   **Line Length**: Max 120 characters.
*   **Namespaces**: File-scoped (e.g., `namespace Content.Shared._RMC14.MyFeature;`).
*   **Fields**: Private fields should be `_camelCase`.
*   **Braces**: Allman style (braces on new lines).

### Adding a New Feature
1.  **Define Data**: Create a Component in `Content.Shared`.
2.  **Define Logic**: Create a System in `Content.Shared` (or split into Server/Client systems if needed).
3.  **Define Entity**: Create a YAML prototype in `Resources/Prototypes`.

### Documentation & Visualization
When explaining complex logic or flows (especially in Docs):
* **Use Mermaid.js**: Always prefer mermaid diagrams over text descriptions for state machines, data flow, or inheritance.
* **Sequence Diagrams**: Use for Client <-> Server interactions (e.g., BUI -> Message -> System -> Event).
* **Flowcharts**: Use for algorithm logic (e.g., Recipe matching logic).

## Agent Guidelines

*   **Continuity**: Maintain the session state in `CONTINUITY.md`. Update it at the start of tasks to reflect goals and progress.
*   **Planning**: Use `PLANS.md` for detailed, step-by-step execution plans for complex tasks.
*   **Uncertainty**: Mark uncertain information as `UNCONFIRMED` in the ledger.