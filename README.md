# No Locked Doors (developer notes)

Lethal Company v81 mod. GUID `nine78.nolockeddoors`. The player page is [release/README.md](release/README.md).

## How it works

### Doors (`Doors.cs`)

`RoundManager.SetLockedDoors(Vector3)` (v81, called from `waitForMainEntranceTeleportToSpawn` on every game) collects the
`DoorLock`s below y -160 that `canBeLocked`, orders them farthest from the main entrance first, and for each draws
`LevelRandom.NextDouble()` against a falling chance (1.1, then / 1.55) and, on a hit, `LevelRandom.Next(2, 90)` for the
pick time before calling `DoorLock.LockDoor(timeToLockPick)`.

- `SetLockedDoors` prefix and finalizer: a flag is set while it runs (when `Unlock.Active`).
- `DoorLock.LockDoor` prefix: skipped while the flag is set; counted for the log line.

The random draws happen in `SetLockedDoors` itself, so `LevelRandom` advances exactly as without the mod and the later
steps (`SetSteamValveTimes`, `SetBigDoorCodes`, `SetExitIDs`) give the same results. `LockDoor` from anywhere else runs
as before. Lock state is local to each game (not networked), so every player needs the mod.

### Keys out of the scrap (`Keys.cs`, 0.1.1, `Keys/RemoveKeys`)

The host picks the day's scrap in `RoundManager.SpawnScrapInLevel` from `currentLevel.spawnableScrap`, and that list is
only final then: LethalLevelLoader 1.7.13 adds its modded items (dynamic rarity) in a `GeneratedFloorPostProcessing`
prefix just before, and DawnLib 0.9.27 has an `On.RoundManager.SpawnScrapInLevel` hook that sets every registered item's
weight (adding back items it finds missing) and takes out weight-0 entries before it calls the method (and puts them back
after). So:

- `SpawnScrapInLevel` prefix, `Priority.Last`: takes the key items out of the list and remembers where they were.
- Postfix, `Priority.First`, and a finalizer: puts them back at the same places.

The moon's table itself never changes, so other mods that read it, LethalLevelLoader's and DawnLib's own bookkeeping, and
switching the setting back all keep working. A key item: its prefab has `KeyItem` (the vanilla Key, modded keys built on
it), or its `itemName` has `key`/`keys` as a whole word (`(?<![\p{L}\p{N}])keys?(?![\p{L}\p{N}])`, case ignored: "Key",
"Rusty key" and "Key-card" match, "Keyboard" and "Monkey" don't). Each moon's removals are logged once per item set.

### Lockpickers out of the store (`Store.cs`, 0.1.1, `Store/HideLockpickers`)

The lockpicker stays in `Terminal.buyableItemsList`: its index there is its buy index, which the buy nodes
(`buyItemIndex`), `itemSalesPercentages`, orders and other mods (LethalLib) refer to, so removing it would shift every
item after it. It's hidden instead, on each player's terminal:

- `Terminal.TextPostProcess` prefix/postfix: when the page had `[buyableItemsList]`, the lockpicker's line
  (`\n* <name>  //  Price: $<n>` and a sale's `   (<n>% OFF!)`) is taken out.
- `Terminal.ParsePlayerSentence` postfix: a result that buys a lockpicker, or any verb's result for a noun that leads to
  one (so `info lockpicker` too), becomes `specialNodes[10]`, the game's reply when it finds no noun.
- `Terminal.LoadNewNodeIfAffordable` prefix: a node with a lockpicker's `buyItemIndex` loads that reply instead and
  nothing is bought (other mods' commands, confirm screens).

Lockpickers: store items whose prefab has `LockPicker`, or named "Lockpicker". The indexes and pages are worked out again
whenever `buyableItemsList` or `allKeywords` is replaced.

### Lock research off (`Research.cs`, 0.1.1, `Research/HideLockResearch`)

By reflection (soft dependencies only for load order), at `Awake` and when the setting changes:

- Company R&D: `CompanyRnD.Api.HideProject("v_lockpicker", reason)` (0.19.2; `ShowProject` to undo). The reason is kept
  apart from other mods' switches, so Lategame Research's pair setting (`TurnOff(v_lockpicker, false)` when Smarter
  Lockpick isn't a project) can't show it again. Older Company R&D: `Api.TurnOff`, with a log line saying so. The
  Breaching Hammer (a weapon that also breaks locked doors) is left alone.
- Lategame Research: `LategameResearch.Api.ExcludeUpgrade("Locksmith" / "Smarter Lockpick", reason)` (0.1.3;
  `IncludeUpgrade` to undo): not projects, not listed or sold in the `lgu` store, not levelled. Older Lategame Research:
  a warning, nothing changed. Lategame Upgrades without Lategame Research isn't touched.

### Unlocking (`Unlock.cs`, 0.2.0, `General/UnlockedBy`, `General/Price`)

The owner's ask: Store / Company R&D / AutoOn, no Disabled (uninstalling is the off switch); AutoOn is the default and
the pack's setting. All four parts above only work while `Unlock.Active`:

- AutoOn: always. Store: once bought at the terminal (`buy no locked doors`, a `ParsePlayerSentence` prefix; the line
  `* No Locked Doors  //  Price: $n` is written after `[buyableItemsList]`, in Store Sections' EASY MODE section, order
  640). The host takes the credits, saves `NoLockedDoors_Bought` in the save file and clears it in
  `StartOfRound.ResetShip`. CompanyRnD: `CompanyRnD.Api.IsResearched("nolockeddoors.unlock")`, a one-level project added
  with `Api.AddUnlock` (tag `lock`) and hidden with `HideProject` in the other modes. Without Company R&D: Store, one
  warning.
- The host works it out and sends mode, price, bought and on/off to every player (`nine78.nolockeddoors.unlock.*`
  named messages), on asking, on every change, and in a `StartOfRound.StartGame` prefix, so research or a LethalConfig
  change counts from the next moon. A client that hasn't heard from the host gets the game's doors.
- `Unlock.Changed` re-applies the research hiding. `Api.IsActive` for other mods.

## Build

`dotnet build -c Release src/NoLockedDoors` (paths in the csproj), then `python -I tools/package_release.py`.

## Checked

Built against v81's Assembly-CSharp (`RoundManager.SetLockedDoors`, `DoorLock.LockDoor(float)`, `RoundManager.SpawnScrapInLevel`,
`Terminal.TextPostProcess`/`ParsePlayerSentence`/`LoadNewNodeIfAffordable`), LethalLevelLoader 1.7.13 and DawnLib 0.9.27
read for when they change the scrap table, Company R&D 0.19.2 and Lategame Research 0.1.3. 0.2.0 (unlocking) built and checked in code only. Not run in the game yet.
