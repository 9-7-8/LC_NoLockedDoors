# No Locked Doors

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoLockedDoors/blob/HEAD/LICENSE)

**Stuck behind a locked door with no key and a monster on the way?** No Locked Doors keeps every facility door open to
you: the doors the game would lock when it builds the map simply stay unlocked.

## What it does

- **No locked doors** in any facility, the game's interiors and modded ones alike.
- **Nothing else changes.** The map, the scrap, the steam valves and the big security doors come out exactly as they
  would without the mod. Keys and lock-pickers still spawn and still work on any door another mod locks.
- **Plays well with lock mods.** A mod that lets players lock doors, or an interior that locks a door on purpose later on,
  still can: only the game's own locking while it builds the map is skipped.

## Setting

| Setting | Default | What it does |
|---|---|---|
| `General / Enabled` | on | Off = doors lock as in the game. Works from the next landing. |

With [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) installed, it's in its menu.

## Multiplayer

**Every player needs it** (with the same setting): each game decides its own door locks when the map is built, so a
player without it would see locked doors that are open for everyone else.
