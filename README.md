# No Locked Doors (developer notes)

Lethal Company v81 mod. GUID `nine78.nolockeddoors`. The player page is [release/README.md](release/README.md).

## How it works

`RoundManager.SetLockedDoors(Vector3)` (v81, called from `waitForMainEntranceTeleportToSpawn` on every game) collects the
`DoorLock`s below y -160 that `canBeLocked`, orders them farthest from the main entrance first, and for each draws
`LevelRandom.NextDouble()` against a falling chance (1.1, then / 1.55) and, on a hit, `LevelRandom.Next(2, 90)` for the
pick time before calling `DoorLock.LockDoor(timeToLockPick)`.

- `SetLockedDoors` prefix and finalizer: a flag is set while it runs (when `General/Enabled`).
- `DoorLock.LockDoor` prefix: skipped while the flag is set; counted for the log line.

The random draws happen in `SetLockedDoors` itself, so `LevelRandom` advances exactly as without the mod and the later
steps (`SetSteamValveTimes`, `SetBigDoorCodes`, `SetExitIDs`) give the same results. `LockDoor` from anywhere else runs
as before. Lock state is local to each game (not networked), so every player needs the mod.

## Build

`dotnet build -c Release src/NoLockedDoors` (paths in the csproj), then `python -I tools/package_release.py`.

## Checked

Built against v81's Assembly-CSharp (`RoundManager.SetLockedDoors`, `DoorLock.LockDoor(float)`). Not run in the game yet.
