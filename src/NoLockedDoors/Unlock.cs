using System;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoLockedDoorsMod
{
    /// <summary>How the crew gets No Locked Doors (0.2.0, setting General/UnlockedBy). There is no "off": not installing the mod is.</summary>
    public enum UnlockedBy
    {
        /// <summary>A one-time purchase in the terminal store, kept with the ship until the crew is fired.</summary>
        Store,
        /// <summary>A one-level Company R&amp;D research project (sold in the store instead when Company R&amp;D isn't installed).</summary>
        CompanyRnD,
        /// <summary>On from the start (the default, and what 0.1.x did).</summary>
        AutoOn,
    }

    /// <summary>Whether the mod's effect is on now (<see cref="Active"/>). The host decides: AutoOn is always on; Store once the crew
    /// has bought it (a ship-wide purchase made by the host, saved with the ship, sent to every player, lost when the crew is
    /// fired, like Trail Lines' lines); CompanyRnD once the project is researched. The host works it out and sends it to every
    /// player, again before each moon (when the lever is pulled), so a setting changed in LethalConfig counts from the next
    /// moon at the latest. A player who hasn't heard from the host (the host doesn't have the mod) gets the game's doors. The
    /// purchase is a line of its own in the store's item list, in an EASY MODE section when Store Sections is installed.</summary>
    [HarmonyPatch]
    internal static class Unlock
    {
        internal const string CrdGuid = "nine78.companyrnd", SectionsGuid = "nine78.storesections", Section = "EASY MODE";
        const string Title = "No Locked Doors", ResearchId = "nolockeddoors.unlock", SaveKey = "NoLockedDoors_Bought";
        const string Effect = "The doors the game would lock in the facility stay unlocked.";
        static readonly string[] Tags = { "lock" };
        static readonly string[] Words = { "nolockeddoors", "unlockeddoors" };
        const string AskMsg = Plugin.Guid + ".unlock.ask", StateMsg = Plugin.Guid + ".unlock.state", BuyMsg = Plugin.Guid + ".unlock.buy";
        const string HideReason = "No Locked Doors: not set to CompanyRnD";

        internal static ConfigEntry<UnlockedBy> ModeEntry;
        internal static ConfigEntry<int> PriceEntry;
        /// <summary>The project's research state, when Company R&amp;D is installed and took the project.</summary>
        static Func<string, bool> researched;
        static System.Reflection.MethodInfo hide, show, turnOff;
        static bool warnedNoCrd;

        static bool bought, heard, hostActive;
        static UnlockedBy hostMode;
        static int hostPrice;
        static bool? lastActive;
        static UnlockedBy? lastMode;
        static (UnlockedBy, int, bool, bool)? lastSent;
        static TerminalNode node;

        /// <summary>Fired when <see cref="Active"/> changes.</summary>
        internal static event Action Changed;

        static bool IsHost => NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening || NetworkManager.Singleton.IsServer;

        internal static void Bind(ConfigFile cfg)
        {
            ModeEntry = cfg.Bind("General", "UnlockedBy", UnlockedBy.AutoOn,
                "How the crew gets unlocked doors. Until then, doors lock as in the game. " +
                "AutoOn (default): on from the start. " +
                "Store: a one-time purchase in the terminal store (\"No Locked Doors\", in an EASY MODE section with Store Sections), kept with the ship until the crew is fired. " +
                "CompanyRnD: a one-level Company R&D research project (without Company R&D it's sold in the store instead, and the log says so once). " +
                "The host's setting counts for everyone, and every player needs the mod. A change counts from the next moon.");
            PriceEntry = cfg.Bind("General", "Price", 150, new ConfigDescription(
                "What No Locked Doors costs when it's sold in the store. The host's price counts for everyone.",
                new AcceptableValueRange<int>(0, 2000)));
            ModeEntry.SettingChanged += (_, __) => Refresh();
            PriceEntry.SettingChanged += (_, __) => Refresh();
        }

        /// <summary>Awake: the Company R&amp;D project and the Store Sections section, both by reflection.</summary>
        internal static void Register()
        {
            if (Chainloader.PluginInfos.ContainsKey(CrdGuid))
            {
                try
                {
                    var api = Type.GetType("CompanyRnD.Api, CompanyRnD");
                    var add = api?.GetMethod("AddUnlock", new[] { typeof(string), typeof(string), typeof(string), typeof(string[]), typeof(string[]) });
                    var isR = api?.GetMethod("IsResearched", new[] { typeof(string) });
                    if (add == null || isR == null) throw new Exception("this Company R&D has no AddUnlock/IsResearched");
                    add.Invoke(null, new object[] { ResearchId, Title, Effect, Tags, null });
                    researched = (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), isR);
                    hide = api.GetMethod("HideProject", new[] { typeof(string), typeof(string) });
                    show = api.GetMethod("ShowProject", new[] { typeof(string), typeof(string) });
                    turnOff = api.GetMethod("TurnOff", new[] { typeof(string), typeof(bool) });
                }
                catch (Exception e) { Plugin.Log.LogWarning("Couldn't add the Company R&D project (CompanyRnD works as Store): " + e.GetBaseException().Message); researched = null; }
            }
            if (Chainloader.PluginInfos.ContainsKey(SectionsGuid))
            {
                try
                {
                    var api = Type.GetType("StoreSectionsMod.Api, StoreSections");
                    var add = api?.GetMethod("AddSection", new[] { typeof(string), typeof(string), typeof(int) });
                    var set = api?.GetMethod("SetSection", new[] { typeof(string), typeof(string) });
                    if (add == null || set == null) Plugin.Log.LogInfo("Store Sections is older than 0.2.0: the store line stays in its usual section");
                    else
                    {
                        add.Invoke(null, new object[] { Section, Section, 640 });   // after Trail Lines (630)
                        set.Invoke(null, new object[] { Title, Section });
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("Couldn't give the store line its Store Sections section: " + e.GetBaseException().Message); }
            }
            Refresh();   // the one warning when Company R&D is missing, and the project shown or hidden
        }

        /// <summary>The host's way to get it; CompanyRnD without Company R&amp;D is Store (one warning).</summary>
        internal static UnlockedBy Mode
        {
            get
            {
                var m = IsHost || !heard ? ModeEntry.Value : hostMode;
                if (m != UnlockedBy.CompanyRnD || researched != null) return m;
                if (!warnedNoCrd) { warnedNoCrd = true; Plugin.Log.LogWarning("UnlockedBy is CompanyRnD but Company R&D isn't installed: No Locked Doors is sold in the store instead."); }
                return UnlockedBy.Store;
            }
        }

        internal static int Price => Mathf.Clamp(IsHost || !heard ? PriceEntry.Value : hostPrice, 0, 10000);
        static bool ForSale => Mode == UnlockedBy.Store && !bought;

        /// <summary>Is the effect on now? The host's answer for everyone.</summary>
        internal static bool Active
        {
            get
            {
                if (!IsHost) return heard && hostActive;
                switch (Mode)
                {
                    case UnlockedBy.AutoOn: return true;
                    case UnlockedBy.Store: return bought;
                    default:
                        try { return researched(ResearchId); } catch { return false; }
                }
            }
        }

        /// <summary>Works the state out again: tells the players (host), shows or hides the Company R&amp;D project, and fires
        /// <see cref="Changed"/>.</summary>
        internal static void Refresh()
        {
            var mode = Mode;
            if (researched != null && lastMode != mode)
            {
                try
                {
                    bool on = mode == UnlockedBy.CompanyRnD;
                    if (hide != null && show != null) (on ? show : hide).Invoke(null, new object[] { ResearchId, HideReason });
                    else turnOff?.Invoke(null, new object[] { ResearchId, !on });
                }
                catch (Exception e) { Plugin.Log.LogWarning("Couldn't show or hide the Company R&D project: " + e.GetBaseException().Message); }
            }
            lastMode = mode;
            bool active = Active;
            if (lastActive != active)
            {
                if (lastActive != null) Plugin.Log.LogInfo(active ? $"{Title} is on ({mode})" : $"{Title} is off until it's {(mode == UnlockedBy.Store ? "bought" : "researched")}");
                lastActive = active;
                try { Changed?.Invoke(); } catch (Exception e) { Plugin.Log.LogWarning(e.GetBaseException().Message); }
            }
            if (IsHost && lastSent != (mode, Price, bought, active)) SendToAll();
        }

        // ---------------- the terminal ----------------
        static string About => Effect + " Until then, doors lock as in the game.";

        static string Answer(Terminal term, bool info)
        {
            var mode = Mode;
            string status = mode == UnlockedBy.AutoOn ? "On from the start on this ship."
                : mode == UnlockedBy.CompanyRnD ? (Active ? "Researched." : "Research it with Company R&D.")
                : bought ? "Bought." : $"Price: ${Price}. Bought once, kept with the ship until the crew is fired.";
            if (info) return $"{Title.ToUpperInvariant()}\n\n{About}\n\n{status}";
            if (mode == UnlockedBy.AutoOn) return $"No need: the doors already stay unlocked on this ship.";
            if (mode == UnlockedBy.CompanyRnD) return $"{Title} isn't sold on this ship: research it with Company R&D.";
            if (bought) return $"You already have {Title}.";
            if (term.groupCredits < Price) return $"You don't have enough credits. {Title} costs ${Price}, and you have ${term.groupCredits}.";
            AskToBuy();
            return $"Bought {Title} for ${Price}.\n\n{Effect} From the next moon. It stays with the ship until the crew is fired.";
        }

        /// <summary>"no locked doors", "buy no locked doors", "info no-locked-doors": letters only, case ignored.</summary>
        static bool? Typed(string typed)
        {
            var words = new string((typed ?? "").ToLowerInvariant().Select(ch => char.IsLetter(ch) ? ch : ' ').ToArray())
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (words.Count == 0) return null;
            bool info = false;
            if (words[0] == "buy") words.RemoveAt(0);
            else if (words[0] == "info") { info = true; words.RemoveAt(0); }
            return Words.Contains(string.Concat(words)) ? info : (bool?)null;
        }

        [HarmonyPatch(typeof(Terminal), "ParsePlayerSentence"), HarmonyPrefix, HarmonyPriority(Priority.High)]
        static bool Parse(Terminal __instance, ref TerminalNode __result)
        {
            if (__instance.currentNode != null && __instance.currentNode.overrideOptions) return true;   // it's asking to confirm something else
            string all = __instance.screenText.text;
            if (__instance.textAdded <= 0 || __instance.textAdded > all.Length) return true;
            var info = Typed(all.Substring(all.Length - __instance.textAdded));
            if (info == null) return true;
            if (node == null)
            {
                node = ScriptableObject.CreateInstance<TerminalNode>();
                node.name = "NoLockedDoorsStore"; node.clearPreviousText = true; node.maxCharactersToType = 35; node.hideFlags = HideFlags.HideAndDontSave;
            }
            node.displayText = "\n\n\n" + Answer(__instance, info.Value) + "\n\n";
            __result = node;
            return false;
        }

        /// <summary>The store line, straight after the store's item list (where Store Sections looks for other mods' lines).</summary>
        [HarmonyPatch(typeof(Terminal), "TextPostProcess"), HarmonyPrefix]
        static void List(ref string modifiedDisplayText)
        {
            const string items = "[buyableItemsList]";
            if (modifiedDisplayText == null || !ForSale) return;
            int at = modifiedDisplayText.IndexOf(items, StringComparison.Ordinal);
            if (at >= 0) modifiedDisplayText = modifiedDisplayText.Insert(at + items.Length, $"\n* {Title}  //  Price: ${Price}");
        }

        // ---------------- buying, saving, being fired ----------------
        static void AskToBuy()
        {
            if (IsHost) { Buy(); return; }
            var msg = NetworkManager.Singleton?.CustomMessagingManager;
            if (msg == null) return;
            using (var w = new FastBufferWriter(4, Allocator.Temp)) msg.SendNamedMessage(BuyMsg, NetworkManager.ServerClientId, w);
        }

        /// <summary>Host: someone bought it at the terminal.</summary>
        static void Buy()
        {
            var term = Object.FindObjectOfType<Terminal>();
            int price = Price;
            if (term == null || !ForSale || term.groupCredits < price) return;
            term.groupCredits -= price;
            term.SyncGroupCreditsClientRpc(term.groupCredits, term.numberOfItemsInDropship);
            bought = true;
            Plugin.Log.LogInfo($"{Title} was bought for ${price}");
            Refresh();
        }

        [HarmonyPatch(typeof(GameNetworkManager), "SaveGame"), HarmonyPostfix]
        static void Save()
        {
            if (!IsHost || StartOfRound.Instance == null || GameNetworkManager.Instance == null) return;
            try { ES3.Save(SaveKey, bought, GameNetworkManager.Instance.currentSaveFileName); }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't save the purchase: " + e.Message); }
        }

        /// <summary>Everyone, when the crew is fired: the purchase goes with the rest of the ship's things.</summary>
        [HarmonyPatch(typeof(StartOfRound), "ResetShip"), HarmonyPostfix]
        static void Fired()
        {
            if (bought) Plugin.Log.LogInfo($"Fired: {Title} was lost");
            bought = false;
            if (IsHost) Save();
            Refresh();
        }

        /// <summary>Host, as the lever is pulled: research done since, or a setting changed, counts on this moon.</summary>
        [HarmonyPatch(typeof(StartOfRound), "StartGame"), HarmonyPrefix]
        static void BeforeMoon()
        {
            if (!IsHost) return;
            lastSent = null;
            Refresh();
        }

        // ---------------- the host's state to every player ----------------
        [HarmonyPatch(typeof(StartOfRound), "Start"), HarmonyPostfix]
        static void Hook()
        {
            heard = false; bought = false; lastSent = null;
            var nm = NetworkManager.Singleton;
            if (IsHost && GameNetworkManager.Instance != null)
            {
                try { bought = ES3.Load(SaveKey, GameNetworkManager.Instance.currentSaveFileName, false); }
                catch (Exception e) { Plugin.Log.LogWarning("Couldn't load the purchase: " + e.Message); }
                if (bought) Plugin.Log.LogInfo($"Loaded from the save: {Title} was bought");
            }
            var msg = nm?.CustomMessagingManager;
            if (msg != null)
            {
                if (nm.IsServer)
                {
                    msg.RegisterNamedMessageHandler(AskMsg, (client, _) => SendTo(client));
                    msg.RegisterNamedMessageHandler(BuyMsg, (_, __) => Buy());
                }
                else
                {
                    msg.RegisterNamedMessageHandler(StateMsg, (_, reader) =>
                    {
                        reader.ReadValueSafe(out byte mode); reader.ReadValueSafe(out int price); reader.ReadValueSafe(out bool b); reader.ReadValueSafe(out bool active);
                        hostMode = (UnlockedBy)mode; hostPrice = price; bought = b; hostActive = active;
                        if (!heard) Plugin.Log.LogInfo($"Host's setting: {hostMode}{(hostMode == UnlockedBy.Store ? $" ${price}{(b ? ", bought" : "")}" : "")}; {(active ? "on" : "off")}");
                        heard = true;
                        Refresh();
                    });
                    using (var w = new FastBufferWriter(4, Allocator.Temp)) msg.SendNamedMessage(AskMsg, NetworkManager.ServerClientId, w);
                }
            }
            Refresh();
        }

        [HarmonyPatch(typeof(StartOfRound), "OnDestroy"), HarmonyPrefix]
        static void Unhook()
        {
            var msg = NetworkManager.Singleton?.CustomMessagingManager;
            msg?.UnregisterNamedMessageHandler(AskMsg);
            msg?.UnregisterNamedMessageHandler(BuyMsg);
            msg?.UnregisterNamedMessageHandler(StateMsg);
            heard = false; bought = false; lastSent = null;
        }

        static void SendTo(ulong client)
        {
            var msg = NetworkManager.Singleton?.CustomMessagingManager;
            if (msg == null || client == NetworkManager.ServerClientId) return;
            using (var w = new FastBufferWriter(16, Allocator.Temp))
            {
                w.WriteValueSafe((byte)Mode); w.WriteValueSafe(Price); w.WriteValueSafe(bought); w.WriteValueSafe(Active);
                msg.SendNamedMessage(StateMsg, client, w, NetworkDelivery.ReliableSequenced);
            }
        }

        static void SendToAll()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || !nm.IsListening || StartOfRound.Instance == null) return;
            lastSent = (Mode, Price, bought, Active);
            foreach (var c in nm.ConnectedClientsIds.ToList()) SendTo(c);
        }
    }
}
