# RMC-14 Project - QWEN.md

## Project Overview

RMC-14 is an asymmetric multiplayer game built on the Robust Toolbox engine, inspired by CMSS13 and Space Station 13. It's a standalone content pack for Space Station 14 that contains all the game-specific content, systems, and assets needed to play the RMC-14 variant of the game.

The project is structured as a content repository that works with the Robust Toolbox engine framework. It contains client, server, and shared components that define the gameplay, mechanics, and assets for the RMC-14 game mode.

## Architecture

The project follows a client-server architecture with shared components:

- **Content.Client**: Client-side code handling user interface, rendering, and client-side gameplay logic
- **Content.Server**: Server-side code managing game state, server logic, and authoritative gameplay systems
- **Content.Shared**: Shared code between client and server, including data structures, networking protocols, and common utilities
- **RobustToolbox**: The underlying game engine providing core functionality like networking, rendering, and ECS framework

## Key Technologies

- **C#/.NET 9**: Primary development language and runtime
- **Robust Toolbox**: Custom game engine built for Space Station 14
- **Entity Component System (ECS)**: Architecture pattern for game objects and systems
- **Git Submodules**: Used to manage the Robust Toolbox engine dependency

## Building and Running

### Prerequisites
- .NET SDK 9.0+
- Python 3.5+
- Git

### Setup Process
1. Clone the repository
2. Run `RUN_THIS.py` to initialize submodules and download the engine
3. Compile the solution using Visual Studio or `dotnet build`

### Running the Game
- **Server**: Execute `runserver.bat` or `dotnet run --project Content.Server`
- **Client**: Execute `runclient.bat` or `dotnet run --project Content.Client`

### Development Workflow
- The project uses a solution file (`SpaceStation14.sln`) for Visual Studio development
- Dependencies are managed through Directory.Packages.props
- Git hooks are installed automatically via the build process

## Project Structure

The project is organized into several main directories:

- **Content.Client/Content.Server/Content.Shared**: Main game logic divided by execution context
- **Content.Analyzers**: Custom Roslyn analyzers for content development
- **Content.Packaging**: Asset packaging and distribution tools
- **Content.Tools**: Various development tools and utilities
- **RobustToolbox**: Git submodule containing the game engine
- **Resources**: Game assets including textures, sounds, and configurations

Each content directory is further organized by game systems (e.g., Chemistry, Medical, Combat, etc.) with each system having its own subdirectory containing relevant code.

## Development Conventions

- Code follows C#/.NET conventions with nullable reference types enabled
- Entity Component System architecture is used throughout
- Server-authoritative model with client prediction and reconciliation
- YAML files are used for data definitions and prototypes
- Git submodules are used to manage engine dependencies

## Testing

The project includes:
- **Content.IntegrationTests**: Integration tests for game systems
- **Content.Benchmarks**: Performance benchmarks
- **Content.Tests**: Unit tests for shared logic

## Contributing

The project welcomes contributions from the community. Issues are tracked in the GitHub repository, and contributors are encouraged to join the Discord server for assistance and coordination.

## License

- Code is licensed under MIT
- Most assets are licensed under CC-BY-SA-3.0
- Some assets may have non-commercial licenses (CC-BY-NC-SA 3.0)