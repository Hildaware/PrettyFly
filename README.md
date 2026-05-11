<p align="center">
  <img src="Media/Images/icon.png" alt="PrettyFly" />
</p>

# PrettyFly

A Dalamud plugin for Final Fantasy XIV that fully replaces the game's default FlyText (the floating combat numbers,
buff/debuff text, and miss/dodge indicators) with a polished, fully customizable alternative.

## Features

- **Per-type customization** — separate config for Auto-Attacks, Abilities, DoTs, Heals, HoTs, Incoming Damage, Buffs,
  and Debuffs.
- **Per-type fonts** — pick a custom font, size, and color for each FlyText type.
- **Color modes** — solid color, or color by attack type / element (Fire, Ice, Wind, Earth, Thunder, Water, Holy,
  Physical, Magic, Darkness).
- **Animation styles** — `Vertical` (clean linear float), `Fountain` (parabolic arc with horizontal spread), `Bam` (
  scale-punch on crits/direct hits), and `Float` upgrades for crits.
- **Nameplate-anchored outgoing text** — your damage and heals float above the actual target nameplate, not a fixed spot
  on screen.
- **Configurable incoming zones** — drag the Incoming Damage, Incoming Heal, and Buff/Debuff zones anywhere on screen
  via the `/pfw` overlay.
- **Action icons** — optionally show the source ability's icon next to the number.
- **Crit / DH treatment** — bigger crits, scale-punch animations, all opt-in.
- **Quiet Mode** — suppress all numeric combat text except immunes (great alongside parsing overlays).
- **Bystander filters** — hide native FlyText that has nothing to do with you (NPC→NPC, Party→NPC, other players, etc.,
  with a master "filter everything not involving you" toggle).
- **Import / Export** — share or back up your full configuration as a single string.
- **DoT / HoT / Pet / Chocobo source remapping** — DoT ticks, HoT ticks, and your pet/chocobo damage are correctly
  attributed to you instead of the game's confusing source.

## Installation

PrettyFly is distributed as a Dalamud plugin.

1. In FFXIV with Dalamud installed, open the plugin installer (`/xlplugins`).
2. Search for **PrettyFly** and install.

Or, for the latest development build, add this repo's manifest URL to your custom plugin repositories in Dalamud
settings.

## Usage

- `/prettyfly` — open the config window.

Configuration is split into tabs:

- **General** — global toggles (Enable, Suppress Native, Quiet Mode, Truncate Large Numbers, Bystander Filters), zone
  positions, damage colors, import/export.
- **Auto-Attacks / Abilities / DoTs / HoTs** — outgoing combat text.
- **Heals** — outgoing healing on others.
- **Incoming Damage** — damage taken by you.
- **Buffs / Debuffs** — applied to you.

Each per-type tab exposes: visibility toggle, font + size, color (custom or by attack type/element), animation type,
crit treatment, float-speed override, icon visibility, and Fountain spread.

## Credits

- **Author:** Sel
- **Repository:** [github.com/Hildaware/PrettyFly](https://github.com/Hildaware/PrettyFly)

## License

See repository for license details.
