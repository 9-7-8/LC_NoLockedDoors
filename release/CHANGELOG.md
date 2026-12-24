# Changelog

## 0.2.0
- **How the crew gets it** (setting `General / UnlockedBy`, replaces `General / Enabled`): `AutoOn` (default) is on from
  the start, as before. `Store` makes it a one-time purchase in the terminal store (`No Locked Doors`, $150 by default,
  setting `General / Price`; in an EASY MODE section with Store Sections), kept with the ship until the crew is fired.
  `CompanyRnD` makes it a one-level Company R&D research project (fed by lock-like scrap); without Company R&D it's sold
  in the store instead. Until then, doors lock as in the game, and keys, lockpickers and lock research stay. The host's
  setting counts for everyone; a change counts from the next moon. To turn the mod off, uninstall it.
- For other mods: `NoLockedDoorsMod.Api.IsActive`.

## 0.1.1
- **No keys in the scrap** (setting `Keys / RemoveKeys`, on): keys are left out when the day's scrap is picked, on every
  moon, modded moons too. That's the game's Key and modded items that are keys or have "key" as a word in their name (not
  a keyboard or a monkey). The log names what was left out.
- **No lockpickers in the store** (setting `Store / HideLockpickers`, on): not listed, the word isn't known, and they
  can't be bought. They keep their place in the store's item list, so other mods and saves aren't affected.
- **No lock research** (setting `Research / HideLockResearch`, on): Company R&D's Lockpicker upgrades are hidden, and with
  Lategame Research, Lategame Upgrades' Locksmith and Smarter Lockpick are neither research projects nor in the `lgu`
  store. Best with Company R&D 0.19.2 and Lategame Research 0.1.3 or newer; neither is needed.

## 0.1.0
- First version: the doors the game would lock when it builds a facility stay unlocked. Doors that other mods lock still lock. Every player needs it.
