using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>Keys out of the scrap (0.1.1, setting Keys/RemoveKeys). The host's game picks the day's scrap in
    /// RoundManager.SpawnScrapInLevel from currentLevel.spawnableScrap. That list isn't final until then: LethalLevelLoader
    /// adds its modded items in a GeneratedFloorPostProcessing prefix just before, and DawnLib's hook around
    /// SpawnScrapInLevel itself sets every registered item's weight (and puts back items it finds missing) before it calls the
    /// game's method. So the key items come out of the list right there, in a prefix that runs after everyone else's, and go
    /// back in at the same places in a postfix that runs before everyone else's (a finalizer too, if the method throws). The
    /// moon's table is left as it was for everything else: other mods that read it, the terminal, and this setting being
    /// switched back on or off at any time.
    ///
    /// A key item is an item whose prefab has the game's KeyItem component (the vanilla Key and any modded key built on
    /// it) or whose name has "key" (or "keys") as a whole word: "Key", "Rusty key", "Key-card", but not "Keyboard" or
    /// "Monkey". Each removal is logged with the moon and the item's name.</summary>
    [HarmonyPatch]
    internal static class Keys
    {
        static readonly Regex KeyWord = new Regex(@"(?<![\p{L}\p{N}])keys?(?![\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly HashSet<string> logged = new HashSet<string>();

        // what was taken out this time, with where it was, so it goes back exactly as it was
        static List<(int at, SpawnableItemWithRarity entry)> taken;
        static List<SpawnableItemWithRarity> from;

        internal static bool IsKey(Item item)
        {
            if (item == null) return false;
            if (item.spawnPrefab != null && item.spawnPrefab.GetComponent<KeyItem>() != null) return true;
            return !string.IsNullOrEmpty(item.itemName) && KeyWord.IsMatch(item.itemName);
        }

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnScrapInLevel)), HarmonyPrefix, HarmonyPriority(Priority.Last)]
        static void Before(RoundManager __instance)
        {
            Restore();   // never left over from an earlier call, but don't trust it
            if (!Plugin.RemoveKeys.Value || !Unlock.Active) return;
            var level = __instance != null ? __instance.currentLevel : null;
            var list = level != null ? level.spawnableScrap : null;
            if (list == null) return;
            List<(int, SpawnableItemWithRarity)> found = null;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && IsKey(list[i].spawnableItem)) (found ??= new List<(int, SpawnableItemWithRarity)>()).Add((i, list[i]));
            if (found == null) return;
            for (int i = found.Count - 1; i >= 0; i--) list.RemoveAt(found[i].Item1);
            taken = found; from = list;
            var names = string.Join(", ", found.Select(f => $"{f.Item2.spawnableItem.itemName} ({f.Item2.rarity})"));
            // once per moon and set of items: every landing would only say the same again
            if (logged.Add(level.PlanetName + "|" + names))
                Plugin.Log.LogInfo($"Keys left out of the scrap on {level.PlanetName}: {names}");
        }

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnScrapInLevel)), HarmonyPostfix, HarmonyPriority(Priority.First)]
        static void After() => Restore();

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnScrapInLevel)), HarmonyFinalizer]
        static Exception Finally(Exception __exception) { Restore(); return __exception; }

        static void Restore()
        {
            if (taken == null) return;
            try
            {
                foreach (var (at, entry) in taken) from.Insert(Math.Min(at, from.Count), entry);
            }
            finally { taken = null; from = null; }
        }
    }
}
