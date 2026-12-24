using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>The plugin: binds the settings and applies the patches. Doors.cs keeps the game's doors unlocked; with no
    /// locked doors, Keys.cs keeps keys out of the scrap, Store.cs hides lockpickers in the store and Research.cs hides
    /// lock research in Company R&amp;D and Lategame Research (0.1.1, the owner's ask). Each is its own setting, on by default; all four only while the mod is unlocked (Unlock.cs, 0.2.0: AutoOn by default, or bought in the store, or researched with Company R&amp;D).
    /// Every player's game does its own door locks and its own terminal, so every player needs it.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    // only so they load first and their APIs are ready in Awake; this mod works without either
    [BepInDependency(Research.CrdGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Research.LrGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Unlock.SectionsGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.nolockeddoors", Name = "No Locked Doors", Version = "0.2.0";
        internal const string Description = "No locked doors inside the facility: the doors the game would lock stay unlocked. Keys stay out of the scrap, lockpickers out of the store, and lock research out of Company R&D and Lategame Research. On from the start, or bought in the store or researched with Company R&D (a setting).";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> RemoveKeys, HideLockpickers, HideResearch;

        void Awake()
        {
            Log = Logger;
            Unlock.Bind(Config);
            RemoveKeys = Config.Bind("Keys", "RemoveKeys", true,
                "On: no keys in the scrap. Keys (the game's, and modded items that are keys or have \"key\" as a word in their name) are left out when the day's scrap is picked, on every moon, modded ones too. " +
                "The host's setting counts (the host picks the scrap). Takes effect from the next landing.");
            HideLockpickers = Config.Bind("Store", "HideLockpickers", true,
                "On: lockpickers aren't in the terminal store. Not listed, the word isn't known and they can't be bought. They keep their place in the store's item list, so other mods and saves aren't affected. " +
                "Each player's own terminal. Takes effect at once.");
            HideResearch = Config.Bind("Research", "HideLockResearch", true,
                "On: research for picking locks is hidden. Company R&D's Lockpicker upgrades, and with Lategame Research, Lategame Upgrades' Locksmith and Smarter Lockpick (not research projects, not in the lgu store). " +
                "For Company R&D the host's setting counts. Takes effect at once.");
            HideResearch.SettingChanged += (_, __) => Research.Apply();
            LethalConfigSupport.TryRegister(Config, Description, Logger, new[] { "General/UnlockedBy", "General/Price", "Keys/RemoveKeys", "Store/HideLockpickers", "Research/HideLockResearch" });
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Unlock.Changed += Research.Apply;
            Unlock.Register();
            Research.Apply();
            Log.LogInfo($"{Name} {Version} loaded; unlocked by {Unlock.Mode}{(Unlock.Mode == UnlockedBy.Store ? " ($" + Unlock.Price + ")" : "")}");
        }
    }
}
