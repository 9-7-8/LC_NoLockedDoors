using System;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>The game locks some facility doors in RoundManager.SetLockedDoors (v81), on every player's game, once the main entrance is
    /// found: it walks the doors farthest from the entrance first and locks each with a falling chance (DoorLock.LockDoor). While that
    /// method runs, DoorLock.LockDoor is skipped, so those doors stay as they were built: unlocked. The game's random numbers are still
    /// drawn exactly as before (they're drawn in SetLockedDoors, not in LockDoor), so everything placed after it (steam valves, big door
    /// codes, exits) comes out the same as without the mod. LockDoor called at any other time (another mod, or a player locking a door
    /// with a mod for that) works as before.</summary>
    [HarmonyPatch]
    internal static class Doors
    {
        static bool building;
        static int kept;

        [HarmonyPatch(typeof(RoundManager), "SetLockedDoors"), HarmonyPrefix]
        static void Before() { building = Plugin.Enabled.Value; kept = 0; }

        [HarmonyPatch(typeof(RoundManager), "SetLockedDoors"), HarmonyFinalizer]
        static Exception After(Exception __exception)
        {
            if (building)
            {
                var level = RoundManager.Instance != null ? RoundManager.Instance.currentLevel : null;
                Plugin.Log.LogInfo($"{kept} door(s) the game would have locked stay unlocked{(level != null ? " on " + level.PlanetName : "")}.");
            }
            building = false;
            return __exception;
        }

        [HarmonyPatch(typeof(DoorLock), nameof(DoorLock.LockDoor)), HarmonyPrefix]
        static bool Lock()
        {
            if (!building) return true;
            kept++;
            return false;
        }
    }
}
