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
```

**Development Note:** The project uses `Dalamud.NET.Sdk` for plugin tooling. Build artifacts go to `bin/Debug/` or `bin/Release/`. The plugin relies on a local Dalamud SDK installation at `../dalamud/` (or via `DALAMUD_HOME` environment variable).

## Architecture & Key Components

### High-Level Flow

1. **Combat Event Capture** (`GameInterop/Hooks.cs` — class `CombatEventListener`): Hooks `AddToScreenLogWithScreenLogKind` to intercept combat events before the game renders them. Fires `OnFlyText` events with a `FlyTextEvent` record struct. Handles DoT source remapping (game reports source==target for ticks) and HoT source remapping for party members.

2. **Event Processing & Entry Creation** (`FlyTextManager.cs`):
   - Subscribes to `CombatEventListener.OnFlyText` (numeric combat events) and `IFlyTextGui.FlyTextCreated` (non-combat: buffs, debuffs, miss, dodge)
   - Categorizes events (`FlyTextCategory`), derives type (`FlyTextType`), resolves colors
   - Caches outgoing ability action IDs per-target (`_lastAbilityByTarget`) so DoT ticks can look up their source ability
   - Resolves icon IDs via Lumina `Action` sheet
   - Maintains `_entries` list; `OnFrameworkUpdate` increments `Age` and removes expired entries

3. **Rendering** (`FlyTextRenderer.cs`):
   - Renders entries to the foreground ImGui draw list each frame
   - Three animation modes: `Vertical` (linear float), `Fountain` (parabolic arc with horizontal spread), `Bam` (scale punch + slow drift — triggers on crit/DH when `BamOnCritOrDh` is set)
   - Resolves anchor: outgoing damage/heal tracks the target's nameplate world position via `MemoryHelpers.GetNamePlateWorldPosition`; incoming events use fixed `FlyTextZone` positions
   - Renders drop shadow + 8-offset border + main text; optionally draws action icon to the left

4. **Configuration** (`Configuration/Configuration.cs`): Contains `Configuration`, `FlyTextTypeConfig`, and `FlyTextZone` in one file.

5. **UI** (`UI/ConfigWindow.cs`, `UI/ZoneOverlay.cs`): ImGui config window and draggable zone positioning overlay. Zone overlay is toggled via `/pfw` command.

### Core Data Structures

- **`FlyTextEntry`** (`FlyTextEntry.cs`): Single floating text instance — position, color, animation state, lifetime, icon ID
- **`FlyTextTypeConfig`**: Per-type settings: `FontSize`, `Color`, `ColorMode`, `AnimationType`, `FountainSpread`, `OverrideFloatSpeed`, `FloatSpeed`, `MakeCritsBigger`, `CritScale`, `ShowIcon`, `BamOnCritOrDh`, `BamPeakScale`, `Hidden`
- **`Configuration`**: Global settings — `Enabled`, `SuppressNative`, `QuietMode`, `TruncateLargeNumbers`, `EntryLifetime`, `FloatSpeed`, `NameplateYOffset`, `AttachIncomingHealToNameplate`, zone positions, color palettes, and per-type configs

### Enums (`Enums.cs`)

- **`FlyTextType`**: `DoT`, `AutoAttack`, `Ability`, `HoT`, `IncomingHeal`
- **`FlyTextCategory`**: `OutgoingDamage`, `OutgoingHeal`, `IncomingDamage`, `IncomingHeal`, `IncomingBuffDebuff`
- **`AnimationType`**: `Vertical`, `Fountain`, `Bam`
- **`ColorMode`**: `Custom`, `ByAttackType`

### Entry Lifecycle

1. Hook fires → `FlyTextManager.OnFlyText()` or `OnFlyTextCreated()` categorizes and creates a `FlyTextEntry`
2. Each frame: `FlyTextRenderer.Draw()` renders all entries; `OnFrameworkUpdate` ages and prunes them
3. Entry expires when `Age >= MaxLifetime`

## Important Notes

- **Unsafe Code**: `AllowUnsafeBlocks` is enabled; `GameInterop/MemoryHelpers.cs` reads `GameObject*` pointers directly. Field offsets can shift on game patches — isolate all game-memory changes there.
- **Hook fragility**: The `AddToScreenLogWithScreenLogKind` signature in `GameInterop/Hooks.cs` will break on game patches. All hook changes are isolated to that file.
- **Color Packing**: ImGui `IM_COL32` format: `A<<24 | B<<16 | G<<8 | R` (not standard ARGB/RGBA).
- **Nullable Reference Types**: Enabled with warnings-as-errors.
- **DoT Tracking**: `_lastAbilityByTarget` caches outgoing ability action IDs per target so DoT ticks (which carry `actionId == 0`) can still resolve their source ability's icon and element color.
- **QuietMode**: When enabled, suppresses all numeric combat events (`Val1 != 0`) except `Invulnerable`/`DebuffInvulnerable`. Useful for parsing overlays that already show numbers.

## Development Workflow

**Adding a new damage type:**
1. Add enum value to `FlyTextType` in `Enums.cs`
2. Add case in `DeriveType()` in `FlyTextManager.cs`
3. Add default `FlyTextTypeConfig` property in `Configuration/Configuration.cs`
4. Add case in `ResolveTypeConfig()` in both `FlyTextManager.cs` and `FlyTextRenderer.cs`

**Adding a new animation type:**
1. Add enum value to `AnimationType` in `Enums.cs`
2. Add `case` in `FlyTextRenderer.Draw()` switch for position calculation
3. Add relevant fields to `FlyTextTypeConfig` and `FlyTextEntry` if needed

**Changing zone positioning:** Update `FlyTextZone` properties, add zone property to `Configuration`, and update `ResolveAnchor()` in `FlyTextRenderer.cs`.

**Hooking new combat events:** Modify `CombatEventListener.Detour()` in `GameInterop/Hooks.cs` and event classification in `FlyTextManager.Categorize()` / `CategorizeNonCombat()`.

## Testing Locally

- Build in Debug mode and copy output to `%APPDATA%\XIVLauncher\addon\Hooks\dev\`
- Launch FFXIV and reload plugins in-game
- `/prettyfly` opens the config window; `/pfw` toggles the zone overlay editor


## Code Standards

- Never trailing comma