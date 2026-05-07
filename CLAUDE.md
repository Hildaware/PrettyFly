# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**PrettyFly** is a Dalamud plugin for Final Fantasy XIV that provides enhanced fly text (floating combat damage/healing numbers) display with extensive customization options. The plugin intercepts combat events and renders custom floating text with configurable animations, colors, and positioning.

**Version:** 7.5.0.0 | **SDK:** Dalamud.NET.Sdk 15.0.0 | **Framework:** .NET 10.0 (Windows) | **Language:** C#

## Build & Develop Commands

```bash
# Build the project (Debug configuration)
dotnet build

# Build the project (Release configuration)
dotnet build -c Release

# Clean build artifacts
dotnet clean

# Build and create output in bin/Debug/
dotnet build PrettyFly.csproj
```

**Development Note:** The project uses `Dalamud.NET.Sdk` for plugin tooling. Build artifacts are output to `bin/Debug/` (Debug) or `bin/Release/` (Release). The plugin relies on a local Dalamud SDK installation at `../dalamud/` (or via `DALAMUD_HOME` environment variable).

## Architecture & Key Components

### High-Level Flow

The plugin follows a standard Dalamud plugin architecture with event-driven data flow:

1. **Combat Event Capture** (`CombatEventListener.cs`): Uses a game interop hook on `AddToScreenLogWithScreenLogKind` to intercept all combat damage/healing events before they are rendered by the game.

2. **Event Processing & Entry Creation** (`FlyTextManager.cs`): 
   - Processes raw combat events into `FlyTextEntry` objects with categorization (outgoing/incoming damage/heal/buffs)
   - Derives text type (DoT, Auto-attack, Ability, HoT, etc.)
   - Resolves colors based on configuration (custom or by attack type/element)
   - Caches action IDs to associate DoT ticks with their source abilities
   - Maintains a list of active entries that expire based on `EntryLifetime`

3. **Rendering** (`FlyTextRenderer.cs`): 
   - Renders entries to the foreground ImGui draw list
   - Resolves anchor positions (nameplates for outgoing, fixed zones for incoming)
   - Applies animation types (Vertical linear float or Fountain with parabolic arc)
   - Handles text scaling, alpha fading, drop shadows, and borders

4. **UI/Configuration** (`ConfigWindow.cs`, `ZoneOverlay.cs`): 
   - ImGui-based configuration window with tabbed interface
   - Visual zone overlay for positioning incoming text anchors
   - Settings persist via Dalamud plugin configuration system

### Core Data Structures

- **`FlyTextEntry`**: Represents a single floating text instance with position, color, animation state, and lifetime
- **`FlyTextTypeConfig`**: Configuration for a specific damage type (DoT, Ability, HoT, etc.) with font size, color mode, animation type, and crit scaling
- **`Configuration`**: Plugin-wide settings including enabled state, suppression flag, zone positions, color palettes for attack types/elements, and per-type configs
- **`FlyTextEvent`** (in `CombatEventListener`): Record struct capturing raw combat event data passed through the hook

### Enums

- **`FlyTextType`**: Damage type classification (DoT, AutoAttack, Ability, HoT, IncomingHeal)
- **`FlyTextCategory`**: Categorization for positioning (OutgoingDamage, OutgoingHeal, IncomingDamage, IncomingHeal, IncomingBuffDebuff)
- **`AnimationType`**: Vertical (linear float) or Fountain (parabolic with horizontal spread)
- **`ColorMode`**: Custom (single color) or ByAttackType (dynamically selected by weapon/spell type or element)

### Key Supporting Classes

- **`CombatEventListener`**: Game interop hook that fires `OnFlyText` events
- **`FontManager`**: Manages ImGui font atlas with custom Miedinger.ttf font at 48px baked size
- **`NamePlateHelper`**: Unsafe helper to get world/nameplate positions from game object addresses
- **`ZoneOverlay`**: Draggable visual overlay for positioning text zones

### Entry Lifecycle

1. Combat event is fired from the hook
2. `FlyTextManager.OnFlyText()` processes it: categorizes, derives type, resolves colors
3. `FlyTextEntry` is added to the active entries list
4. Each frame, `FlyTextRenderer.Draw()` renders all entries and `FlyTextManager.OnFrameworkUpdate()` increments age
5. When `Age >= MaxLifetime`, entry is removed from the list

## Configuration

Plugin configuration is persisted in Dalamud's plugin config system (serialized via `Configuration.cs`). Key settings:

- **Enabled**: Master toggle
- **SuppressNative**: Hide game's native fly text when plugin is active
- **Zone Positions**: Three configurable zones for incoming damage, heals, and buffs/debuffs
- **Color Palettes**: Attack type colors (Physical/Magic/Darkness), element colors (Fire/Ice/Wind/Earth/Thunder/Water/Holy)
- **Type Configs**: Per-damage-type customization (font size, color mode, animation, float speed, crit scaling)

## Dalamud Integration Points

- **`IDalamudPluginInterface`**: Plugin lifecycle, config persistence, UI builder
- **`IFlyTextGui`**: Hook to native fly text events (supplement to combat event hook)
- **`IGameGui`**: Screen/world coordinate conversions for positioning
- **`IObjectTable`**: Access to game objects for position lookups
- **`IFramework`**: Per-frame update event for animation aging
- **`ICommandManager`**: `/prettyfly` chat command to toggle config window
- **`IGameInteropProvider`**: Signature-based function hooking for combat events
- **`IDataManager`**: Access to Lumina Excel sheets for action/aspect data

## Important Notes

- **Unsafe Code**: Project enables `AllowUnsafeBlocks` for interop with `Character*` and `GameObject*` pointers
- **Nullable Reference Types**: Enabled with warnings-as-errors to catch null issues early
- **Color Packing**: ARGB format used throughout (A<<24 | B<<16 | G<<8 | R)
- **DoT Tracking**: Outgoing ability action IDs are cached per-target to correctly identify DoT ticks from the same cast
- **Hot/Periodic Heal Handling**: Game reports periodic heals as originating from the recipient (source==target); the hook remaps these to the local player when they're on party members

## Project Structure

```
PrettyFly/
├── Plugin.cs                   # Entry point, DI setup, lifecycle
├── FlyTextManager.cs           # Core event processing and entry lifecycle
├── FlyTextRenderer.cs          # ImGui rendering logic
├── CombatEventListener.cs      # Game interop hook for combat events
├── ConfigWindow.cs             # ImGui settings panel
├── ZoneOverlay.cs              # Visual zone positioning overlay
├── Configuration.cs            # Serializable config classes
├── FontManager.cs              # ImGui font atlas management
├── NamePlateHelper.cs          # Unsafe helpers for position lookup
├── GlobalUsings.cs             # Global using directives
├── *Type.cs                    # Enum definitions (FlyTextType, FlyTextCategory, AnimationType, ColorMode)
├── FlyTextEntry.cs             # Data model for a single text instance
├── FlyTextZone.cs              # Serializable position container
├── PrettyFly.csproj            # Project file
├── PrettyFly.sln               # Solution file
├── PrettyFly.json              # Plugin manifest
├── packages.lock.json          # NuGet lock file
└── Media/
    └── Fonts/
        └── Miedinger.ttf       # Custom font asset
```

## Dependencies

- **Dalamud.NET.Sdk 15.0.0**: Plugin framework and tooling
- **Colourful 3.2.0**: Color space conversions (imported but may not be actively used in current version)

## Development Workflow

When modifying PrettyFly:

1. **Adding a new damage type**: Define enum value in `FlyTextType`, add case handling in `DeriveType()`, add default `FlyTextTypeConfig` in `Configuration`, add rendering logic in `FlyTextRenderer.ResolveTypeConfig()`
2. **Adjusting colors/animations**: Modify `FlyTextTypeConfig` defaults or UI in `ConfigWindow` to expose new knobs
3. **Changing zone positioning**: Update `FlyTextZone` properties, zone enum cases, and rendering anchor resolution in `FlyTextRenderer.ResolveAnchor()`
4. **Hooking new combat events**: Modify `CombatEventListener.Detour()` logic and event classification in `FlyTextManager.Categorize()` / `CategorizeNonCombat()`

## Testing Locally

- Build the project in Debug mode
- Copy build output to your local Dalamud plugin directory (typically `%APPDATA%\XIVLauncher\addon\Hooks\dev\`)
- Launch FFXIV and reload plugins in-game
- Use `/prettyfly` command to open config window and `/pfw` for zone editor (zone overlay toggles on demand)

