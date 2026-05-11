<p>
  <img src="Media/Images/icon.png" alt="PrettyFly" />
</p>

# PrettyFly

A Dalamud plugin for Final Fantasy XIV that fully replaces the game's default FlyText (the floating combat numbers,
buff/debuff text, and miss/dodge indicators) with a polished, fully customizable alternative.

## Features

- **Per-type customization** — separate config for Auto-Attacks, Abilities, DoTs, Heals, HoTs, Incoming Damage, Buffs,
  and Debuffs.
- **Per-type fonts** — pick a custom font, size, and color for each FlyText type.
- **Animation styles**
- **Nameplate-anchored outgoing text** — your damage and heals float above the actual target nameplate, not a fixed spot
  on screen.
- **Configurable incoming zones** — drag the Incoming Damage, Incoming Heal, and Buff/Debuff zones anywhere on screen.
- **Action icons** — optionally show the source ability's icon next to the number.
- **Quiet Mode** — suppress all numeric combat text except immunes (good for ignoring all spammy FlyText).
- **Filtering** — hide native FlyText that has nothing to do with you (NPC→NPC, Party→NPC, other players, etc.,
  with a master "filter everything not involving you" toggle).
- **Import / Export**

## Usage

- `/prettyfly` — open the config window.

Configuration is split into tabs:

- **General** — global toggles (Enable, Suppress Native, Quiet Mode, Truncate Large Numbers, Bystander Filters), zone
  positions, damage colors, import/export.
- **Auto-Attacks / Abilities / DoTs / HoTs** — outgoing combat text.
- **Heals** — outgoing healing on others.
- **Incoming Damage** — damage taken by you.
- **Buffs / Debuffs** — applied to you.

## Credits

- **Author:** Sel
- **Repository:** [github.com/Hildaware/PrettyFly](https://github.com/Hildaware/PrettyFly)

## License

See repository for license details.
