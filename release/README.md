# No Locked Doors

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoLockedDoors/blob/HEAD/LICENSE)

**Stuck behind a locked door with no key and a monster on the way?** No Locked Doors keeps every facility door open to
you: the doors the game would lock when it builds the map simply stay unlocked. And with nothing locked, nothing for
opening locks clutters up the game: no keys in the scrap, no lockpickers in the store, no lock research.

## What it does

- **No locked doors** in any facility, the game's interiors and modded ones alike.
- **No keys in the scrap**, on any moon, modded ones too: the game's Key and modded keys (items with "key" as a word in
  their name; a keyboard or a monkey is safe). The rest of the scrap comes as usual.
- **No lockpickers in the store.** Not listed, the word isn't known, and they can't be bought. Lockpickers you already
  have still work.
- **No lock research.** With [Company R&D](https://github.com/9-7-8/company-rnd), its Lockpicker upgrades are hidden.
  With [Lategame Research](https://github.com/9-7-8/LC_LategameResearch), Lategame Upgrades' Locksmith and Smarter
  Lockpick are neither research projects nor in the `lgu` store. Neither mod is needed.
- **The map stays the same.** The map, the steam valves and the big security doors come out exactly as they would
  without the mod.
- **Plays well with lock mods.** A mod that lets players lock doors, or an interior that locks a door on purpose later on,
  still can: only the game's own locking while it builds the map is skipped.

## Setting

| Setting | Default | What it does |
|---|---|---|
| `General / UnlockedBy` | AutoOn | How the crew gets it. AutoOn: on from the start. Store: bought once in the terminal store (`buy no locked doors`), kept until the crew is fired. CompanyRnD: researched with [Company R&D](https://github.com/9-7-8/company-rnd) (sold in the store without it). Until then, everything is as in the game. The host's setting counts; from the next moon. |
| `General / Price` | 150 | The store price (Store). With [Store Sections](https://github.com/9-7-8/LC_StoreSections) it's under EASY MODE. |
| `Keys / RemoveKeys` | on | Off = keys spawn as scrap as in the game. The host's setting counts; from the next landing. |
| `Store / HideLockpickers` | on | Off = the store sells lockpickers. Each player's own terminal; at once. |
| `Research / HideLockResearch` | on | Off = lock research comes back. For Company R&D the host's setting counts; at once. |

With [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) installed, it's in its menu.

To turn the mod off, uninstall it.

## Multiplayer

**Every player needs it** (with the same setting): each game decides its own door locks when the map is built, so a
player without it would see locked doors that are open for everyone else.
