using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>No lockpickers in the store (0.1.1, setting Store/HideLockpickers). The lockpicker stays in
    /// Terminal.buyableItemsList, where it was: an item's place in that array is its buy index, which the buy nodes, the
    /// sales, saves of what's on order, LethalLib and other mods all refer to. Taking it out would move every item after it.
    /// So it's hidden instead, on each player's own terminal:
    /// - TextPostProcess: its line is taken out of the store page ([buyableItemsList]).
    /// - ParsePlayerSentence: a word that leads to it ("lockpicker", "buy lockpicker", "info lockpicker") gets the game's own
    ///   reply to a word it doesn't know.
    /// - LoadNewNodeIfAffordable: anything else that asks to buy it (another mod's command, a confirm screen) gets that reply
    ///   too, and nothing is bought.
    /// Lockpickers are the store items whose prefab has the game's LockPicker component (the vanilla one and modded ones
    /// built on it), or named "Lockpicker".</summary>
    [HarmonyPatch]
    internal static class Store
    {
        /// <summary>Hidden only while the doors stay unlocked (until then, lockpickers are useful).</summary>
        static bool Hide => Plugin.HideLockpickers.Value && Unlock.Active;

        static Item[] seenItems;
        static TerminalKeyword[] seenWords;
        static readonly HashSet<int> hidden = new HashSet<int>();
        static readonly HashSet<TerminalNode> hiddenNodes = new HashSet<TerminalNode>();

        static bool IsLockpicker(Item item) =>
            item != null && ((item.spawnPrefab != null && item.spawnPrefab.GetComponent<LockPicker>() != null)
                || new string((item.itemName ?? "").Where(char.IsLetter).ToArray()).ToLowerInvariant() == "lockpicker");

        /// <summary>Works out which buy indexes and which terminal pages are the lockpickers', again whenever a mod has
        /// changed the store's items or the terminal's words (they replace the arrays when they add to them).</summary>
        static void Refresh(Terminal t)
        {
            var items = t.buyableItemsList;
            var words = t.terminalNodes != null ? t.terminalNodes.allKeywords : null;
            if (items == seenItems && words == seenWords) return;
            seenItems = items; seenWords = words;
            hidden.Clear(); hiddenNodes.Clear();
            if (items != null)
                for (int i = 0; i < items.Length; i++)
                    if (IsLockpicker(items[i])) hidden.Add(i);
            if (hidden.Count == 0 || words == null) return;
            var nouns = new HashSet<TerminalKeyword>();
            foreach (var w in words)
                if (w != null && w.compatibleNouns != null)
                    foreach (var cn in w.compatibleNouns)
                        if (cn != null && cn.noun != null && cn.result != null && hidden.Contains(cn.result.buyItemIndex)) nouns.Add(cn.noun);
            foreach (var w in words)
                if (w != null && w.compatibleNouns != null)
                    foreach (var cn in w.compatibleNouns)
                        if (cn != null && cn.result != null && nouns.Contains(cn.noun)) hiddenNodes.Add(cn.result);
            Plugin.Log.LogInfo($"Hidden in the store: {string.Join(", ", hidden.Select(i => items[i].itemName))} ({hiddenNodes.Count} terminal pages, the words {string.Join(", ", nouns.Select(n => n.word))})");
        }

        static bool IsHidden(Terminal t, TerminalNode node)
        {
            if (node == null || t == null) return false;
            Refresh(t);
            return hidden.Contains(node.buyItemIndex) || hiddenNodes.Contains(node);
        }

        /// <summary>The game's reply to a word it doesn't know (what ParsePlayerSentence gives when it finds no noun).</summary>
        static TerminalNode Unknown(Terminal t) =>
            t.terminalNodes != null && t.terminalNodes.specialNodes != null && t.terminalNodes.specialNodes.Count > 10 ? t.terminalNodes.specialNodes[10] : null;

        [HarmonyPatch(typeof(Terminal), "TextPostProcess"), HarmonyPrefix]
        static void ListBefore(string modifiedDisplayText, out bool __state) =>
            __state = Hide && modifiedDisplayText != null && modifiedDisplayText.Contains("[buyableItemsList]");

        [HarmonyPatch(typeof(Terminal), "TextPostProcess"), HarmonyPostfix]
        static void ListAfter(Terminal __instance, bool __state, ref string __result)
        {
            if (!__state || __result == null) return;
            Refresh(__instance);
            foreach (var i in hidden)
            {
                // the game's line: "\n* <name>  //  Price: $<price>", then "   (<n>% OFF!)" on a sale
                var line = Regex.Escape("\n* " + seenItems[i].itemName + "  //  Price: $") + @"-?\d+(   \(-?\d+% OFF!\))?";
                __result = Regex.Replace(__result, line, "");
            }
        }

        [HarmonyPatch(typeof(Terminal), "ParsePlayerSentence"), HarmonyPostfix]
        static void Words(Terminal __instance, ref TerminalNode __result)
        {
            if (!Hide || !IsHidden(__instance, __result)) return;
            var unknown = Unknown(__instance);
            if (unknown != null) __result = unknown;
        }

        [HarmonyPatch(typeof(Terminal), "LoadNewNodeIfAffordable"), HarmonyPrefix]
        static bool Buy(Terminal __instance, TerminalNode node)
        {
            if (!Hide || node == null || node.buyItemIndex < 0) return true;
            Refresh(__instance);
            if (!hidden.Contains(node.buyItemIndex)) return true;
            Plugin.Log.LogInfo("A lockpicker wasn't bought: they're not sold (Store/HideLockpickers).");
            var unknown = Unknown(__instance);
            if (unknown != null) __instance.LoadNewNode(unknown);
            return false;
        }
    }
}
