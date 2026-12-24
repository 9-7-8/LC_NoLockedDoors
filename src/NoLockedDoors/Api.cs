namespace NoLockedDoorsMod
{
    /// <summary>For other mods (0.2.0), by reflection or a soft dependency.</summary>
    public static class Api
    {
        /// <summary>True while the doors the game would lock stay unlocked: always with UnlockedBy AutoOn (the default), once
        /// bought (Store) or researched (CompanyRnD) otherwise. On a client it's the host's answer as last sent.</summary>
        public static bool IsActive => Unlock.Active;

        /// <summary>How the crew gets it on this ship (the host's setting; CompanyRnD without Company R&amp;D reads Store).</summary>
        public static UnlockedBy UnlockedBy => Unlock.Mode;
    }
}
