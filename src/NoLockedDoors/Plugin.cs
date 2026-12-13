using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NoLockedDoorsMod
{
    /// <summary>The plugin: binds the setting and applies the patches (Doors.cs). Every player's game does its own (door locks are
    /// set on each game separately when the map is built), so every player needs it.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.nolockeddoors", Name = "No Locked Doors", Version = "0.1.0";
        internal const string Description = "No locked doors inside the facility: the doors the game would lock when it builds the map stay unlocked. Keys and lock-pickers still work on doors other mods lock.";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "On: the doors the game would lock when it builds a facility stay unlocked. Doors that other mods lock (for example a mod that lets players lock doors) still lock. " +
                "Every player needs the mod with the same setting, because each game sets its own door locks. Takes effect from the next landing.");
            LethalConfigSupport.TryRegister(Config, Description, Logger, new[] { "General/Enabled" });
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"{Name} {Version} loaded{(Enabled.Value ? "" : "; it's turned off in the settings")}");
        }
    }
}
