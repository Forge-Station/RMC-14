# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

RMC-14 is a multiplayer game built on the RobustToolbox engine (Space Station 14 engine). It's a fork with two main content packs: RMC-14 (core) and Forge (experimental features on the FalloutMode branch).

## Build & Run Commands

```bash
# First-time setup (initializes git submodules)
python RUN_THIS.py

# Build
dotnet build

# Run client and server (separate terminals)
dotnet run --project Content.Client
dotnet run --project Content.Server

# Windows batch files
runclient.bat / runserver.bat
runclient - Release.bat / runserver - Release.bat
```

## Testing

```bash
# Unit tests (use DebugOpt configuration)
dotnet test Content.Tests/Content.Tests.csproj --configuration DebugOpt

# Integration tests
dotnet test Content.IntegrationTests/Content.IntegrationTests.csproj --configuration DebugOpt

# Run a single test by filter
dotnet test Content.Tests/Content.Tests.csproj --configuration DebugOpt --filter "FullyQualifiedName~TestClassName"

# YAML validation
dotnet run --project Content.YAMLLinter
```

## Architecture

### Three-Tier Content Layer Pattern

The codebase follows strict client/server/shared separation:

```
Content.Shared/   - Code shared between client and server (components, events, shared systems)
Content.Server/   - Server-only logic (authoritative game state, database, admin)
Content.Client/   - Client-only logic (UI, rendering, input handling)
```

**Rule**: Server and Client projects can reference Shared, but never each other.

### Entity Component System (ECS)

The game uses an ECS architecture where:

**Components** are data containers (no logic):
```csharp
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(MySystem))]  // Restricts which systems can modify
public sealed partial class MyComponent : Component
{
    [DataField, AutoNetworkedField]  // Serializable + networked
    public int MyValue;
}
```

**Systems** contain all logic:
```csharp
public sealed class MySystem : EntitySystem
{
    [Dependency] private readonly OtherSystem _other = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<MyComponent, SomeEvent>(OnSomeEvent);
    }

    private void OnSomeEvent(Entity<MyComponent> ent, ref SomeEvent args) { }
}
```

### Shared/Split System Pattern

For features needing different client/server behavior:
```
Content.Shared/Feature/SharedFeatureSystem.cs   - Base class with shared logic
Content.Server/Feature/FeatureSystem.cs         - Server override
Content.Client/Feature/FeatureSystem.cs         - Client override
```

### Component Attributes

- `[RegisterComponent]` - Required for all components
- `[NetworkedComponent]` - Component state syncs to clients
- `[AutoGenerateComponentState]` - Auto-generates network serialization
- `[AutoNetworkedField]` - Field syncs automatically
- `[DataField]` - Field is serializable (YAML prototypes)
- `[Access(typeof(System))]` - Restricts component field access
- `[ByRefEvent]` - Event passed by reference for performance

### Prototype System (YAML)

Game entities are defined in YAML at `Resources/Prototypes/`:
```yaml
- type: entity
  parent: BaseItem
  id: MyItem
  name: my item
  components:
  - type: Sprite
    sprite: path/to/sprite.rsi
  - type: MyComponent
    myValue: 42
```

**Conventions**:
- RMC-14 content: `Resources/Prototypes/_RMC14/`
- Forge content: `Resources/Prototypes/_Forge/`
- Use 2-space indentation for YAML files

### Key Directories

```
Content.Shared/_RMC14/    - RMC-14 shared game code
Content.Server/_RMC14/    - RMC-14 server code
Content.Client/_RMC14/    - RMC-14 client code
Content.*/_Forge/         - Forge experimental features
Resources/Prototypes/     - YAML entity/prototype definitions
Resources/Textures/       - RSI sprite files
Resources/Audio/          - Sound files
Resources/Locale/         - Localization strings (FTL format)
RobustToolbox/            - Engine submodule (do not modify directly)
```

## Code Style

- 4 spaces indentation (2 for YAML/XML)
- 120 character max line length
- File-scoped namespaces: `namespace Content.Shared._RMC14.Feature;`
- Private fields: `_camelCase` with underscore prefix
- Use `var` when type is apparent
- Allman brace style (braces on new lines)

## Dependency Injection

Systems use attribute-based DI:
```csharp
[Dependency] private readonly IPrototypeManager _prototypes = default!;
[Dependency] private readonly SharedTransformSystem _transform = default!;
```

## Event Subscriptions

```csharp
// Component events
SubscribeLocalEvent<ComponentType, EventType>(OnEvent);

// Inventory relay (for equipment effects)
SubscribeLocalEvent<ComponentType, InventoryRelayedEvent<EventType>>(OnEventRelayed);
```

## Agent Guidelines (from AGENTS.md)

When working on complex tasks:
1. Maintain `CONTINUITY.md` as a persistent ledger surviving context compaction
2. Use `PLANS.md` for detailed execution plans with progress tracking
3. Mark uncertain information as `UNCONFIRMED`

## Common Patterns

### Adding a New Feature

1. Create component in `Content.Shared/_RMC14/Feature/FeatureComponent.cs`
2. Create system in `Content.Shared/_RMC14/Feature/FeatureSystem.cs`
3. Add server/client overrides if needed
4. Create prototype YAML in `Resources/Prototypes/_RMC14/`
5. Add locale strings in `Resources/Locale/en-US/_RMC14/`

### Network Synchronization

Components marked `[NetworkedComponent]` with `[AutoGenerateComponentState]` auto-sync. For custom serialization:
```csharp
public override void Initialize()
{
    SubscribeLocalEvent<MyComponent, ComponentGetState>(OnGetState);
    SubscribeLocalEvent<MyComponent, ComponentHandleState>(OnHandleState);
}
```

## RobustToolbox Engine

The engine is a git submodule at `RobustToolbox/`. Key engine namespaces:
- `Robust.Shared` - Shared engine code
- `Robust.Server` / `Robust.Client` - Platform-specific engine
- `Robust.Shared.GameObjects` - ECS framework
- `Robust.Shared.Prototypes` - Prototype/YAML system
