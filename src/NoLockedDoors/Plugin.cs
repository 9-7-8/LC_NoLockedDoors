using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>The plugin: binds the settings and applies the patches. Doors.cs keeps the game's doors unlocked; with no
    /// locked doors, Keys.cs keeps keys out of the scrap, Store.cs hides lockpickers in the store and Research.cs hides
    /// lock research in Company R&amp;D and Lategame Research (0.1.1, the owner's ask). Each is its own setting, on by default.
    /// Every player's game does its own door locks and its own terminal, so every player needs it.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    // only so they load first and their APIs are ready in Awake; this mod works without either
    [BepInDependency(Research.CrdGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Research.LrGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.nolockeddoors", Name = "No Locked Doors", Version = "0.1.1";
        internal const string Description = "No locked doors inside the facility: the doors the game would lock stay unlocked. Keys stay out of the scrap, lockpickers out of the store, and lock research out of Company R&D and Lategame Research.";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled, RemoveKeys, HideLockpickers, HideResearch;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "On: the doors the game would lock when it builds a facility stay unlocked. Doors that other mods lock (for example a mod that lets players lock doors) still lock. " +
                "Every player needs the mod with the same setting, because each game sets its own door locks. Takes effect from the next landing.");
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
            LethalConfigSupport.TryRegister(Config, Description, Logger, new[] { "General/Enabled", "Keys/RemoveKeys", "Store/HideLockpickers", "Research/HideLockResearch" });
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Research.Apply();
            Log.LogInfo($"{Name} {Version} loaded{(Enabled.Value ? "" : "; it's turned off in the settings")}");
        }
    }
}
