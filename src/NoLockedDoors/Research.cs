using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>Locked-door research off (0.1.1, setting Research/HideLockResearch). With no locked doors, research that
    /// makes picking or opening locks better has nothing to do, so it's hidden, not only made unbuyable:
    /// - Company R&amp;D: the Lockpicker upgrades (project v_lockpicker, fed by lock-like scrap such as keys), through
    ///   CompanyRnD.Api.HideProject (0.19.2+), which keeps our reason apart from other mods' switches. With an older
    ///   Company R&amp;D it falls back to Api.TurnOff, which another mod (Lategame Research's pairs) may switch back on.
    /// - Lategame Upgrades, when Lategame Research makes its upgrades research projects: Locksmith (the lock-picking
    ///   minigame) and Smarter Lockpick, through LategameResearch.Api.ExcludeUpgrade (0.1.3+): not a project, not in the
    ///   lgu store, not sold, not levelled.
    /// Both are found by reflection, so this mod needs neither. Not hidden: Company R&amp;D's Breaching Hammer, a weapon that also
    /// breaks locked doors (doors other mods lock still lock).</summary>
    internal static class Research
    {
        internal const string CrdGuid = "nine78.companyrnd", LrGuid = "nine78.lategameresearch";
        const string Reason = "No Locked Doors: there are no locked doors to open";
        static readonly string[] CrdProjects = { "v_lockpicker" };
        static readonly string[] LguUpgrades = { "Locksmith", "Smarter Lockpick" };
        static bool hiddenNow;

        internal static void Apply()
        {
            bool hide = Plugin.HideResearch.Value && Unlock.Active;   // until the doors stay unlocked, lock research is useful
            // nothing to take back if it was never hidden
            if (!hide && !hiddenNow) return;
            hiddenNow = hide;
            try { CompanyRnD(hide); } catch (Exception e) { Plugin.Log.LogWarning("Couldn't change Company R&D's projects: " + e.GetBaseException().Message); }
            try { LategameResearch(hide); } catch (Exception e) { Plugin.Log.LogWarning("Couldn't change Lategame Research's upgrades: " + e.GetBaseException().Message); }
        }

        static void CompanyRnD(bool hide)
        {
            if (!Chainloader.PluginInfos.ContainsKey(CrdGuid)) return;
            var api = AccessTools.TypeByName("CompanyRnD.Api");
            var call = api?.GetMethod(hide ? "HideProject" : "ShowProject", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string) }, null);
            var turnOff = api?.GetMethod("TurnOff", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(bool) }, null);
            if (call == null && turnOff == null) { Plugin.Log.LogWarning("Company R&D has no way to hide a project in this version (0.14.0 or newer has)."); return; }
            foreach (var id in CrdProjects)
            {
                object found = call != null ? call.Invoke(null, new object[] { id, Reason }) : turnOff.Invoke(null, new object[] { id, hide });
                if (found is bool b && b) Plugin.Log.LogInfo($"Company R&D project {id} {(hide ? "hidden" : "shown again")}");
            }
            if (call == null && hide)
                Plugin.Log.LogInfo("Company R&D is older than 0.19.2: the projects were turned off with TurnOff, which another mod may turn back on.");
        }

        static void LategameResearch(bool hide)
        {
            if (!Chainloader.PluginInfos.ContainsKey(LrGuid)) return;
            var api = AccessTools.TypeByName("LategameResearch.Api");
            var call = api?.GetMethod(hide ? "ExcludeUpgrade" : "IncludeUpgrade", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string) }, null);
            if (call == null)
            {
                if (hide) Plugin.Log.LogWarning("Lategame Research is older than 0.1.3: Locksmith and Smarter Lockpick stay research projects.");
                return;
            }
            foreach (var name in LguUpgrades) call.Invoke(null, new object[] { name, Reason });
            Plugin.Log.LogInfo($"Lategame Upgrades' {string.Join(" and ", LguUpgrades)} {(hide ? "taken out" : "back")} (Lategame Research)");
        }
    }
}
