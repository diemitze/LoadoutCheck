using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Matchmaker;
using HarmonyLib;
using TMPro;

namespace LoadoutCheck
{
    // Pressing READY with gaps in the loadout asks for confirmation first.
    internal static class ReadyCheck
    {
        public static bool Bypass;
        public const string NL = "\n";

        public static List<string> Missing(IEftSession session)
        {
            var missing = new List<string>();
            try
            {
                var inv = session?.Profile?.Inventory;
                if (inv == null) return missing;

                // the secured container can't be opened in raid, so its contents don't count
                var secure = new HashSet<Item>();
                var secureItem = inv.Equipment.GetSlot(EquipmentSlot.SecuredContainer)?.ContainedItem;
                if (secureItem != null) foreach (var i in secureItem.GetAllItems()) secure.Add(i);

                var usable = inv.GetPlayerItems(EPlayerItems.Equipment).Where(i => !secure.Contains(i)).ToList();

                var have = new HashSet<Tag>();
                foreach (var item in usable)
                {
                    var t = MedTags.Of(item);
                    foreach (var tag in MedTags.Order)
                        if ((t & tag) != 0) have.Add(tag);
                }

                Need(missing, have, Tag.HeavyBleed, "Heavy bleed med");
                Need(missing, have, Tag.LightBleed, "Light bleed med");
                Need(missing, have, Tag.Fracture, "Splint");
                Need(missing, have, Tag.Pain, "Painkiller");
                Need(missing, have, Tag.Heal, "Health kit");
                if (Plugin.CheckFood.Value)
                {
                    Need(missing, have, Tag.Water, "Water");
                    Need(missing, have, Tag.Food, "Food");
                }

                Ammo(missing, inv, usable);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Loadout check failed: " + e.Message);
                missing.Clear();
            }
            return missing;
        }

        private static void Need(List<string> missing, HashSet<Tag> have, Tag tag, string text)
        {
            if (!have.Contains(tag)) missing.Add(text);
        }

        private static void Ammo(List<string> missing, Inventory inv, List<Item> usable)
        {
            var guns = new[] { EquipmentSlot.FirstPrimaryWeapon, EquipmentSlot.SecondPrimaryWeapon, EquipmentSlot.Holster }
                .Select(s => inv.Equipment.GetSlot(s)?.ContainedItem as Weapon)
                .Where(w => w != null)
                .ToList();

            if (guns.Count == 0)
            {
                missing.Add("A weapon");
                return;
            }

            var ammoByCaliber = new Dictionary<string, int>();
            foreach (var a in usable.OfType<Ammo>())
                ammoByCaliber[a.Caliber] = (ammoByCaliber.TryGetValue(a.Caliber, out var n) ? n : 0) + a.StackObjectsCount;

            foreach (var gun in guns.GroupBy(g => g.AmmoCaliber).Select(g => g.First()))
            {
                ammoByCaliber.TryGetValue(gun.AmmoCaliber, out var have);
                if (have < Plugin.MinAmmo.Value)
                    missing.Add($"Ammo for {gun.ShortName.Localized()} ({have} of {Plugin.MinAmmo.Value})");
            }
        }
    }

    // NEXT on the side selection screen leads to the map list, so this is the last
    // stop before picking a map. Scav raids are never checked.
    [HarmonyPatch]
    internal static class SideNextPatch
    {
        private static MethodBase TargetMethod()
            => AccessTools.Method(typeof(MatchMakerSideSelectionScreen.RaidSideSelectionScreenController), "ShowNextScreen");

        [HarmonyPrefix]
        private static bool Prefix(object __instance)
        {
            if (ReadyCheck.Bypass || !Plugin.AskBeforeRaid.Value) return true;
            if (!(__instance is MatchMakerSideSelectionScreen.RaidSideSelectionScreenController ctl)) return true;
            if (ctl.RaidSettings == null || !ctl.RaidSettings.IsPmc) return true;

            var missing = ReadyCheck.Missing(ctl.Session);
            if (missing.Count == 0 || ItemUiContext.Instance == null) return true;

            var text = "You are missing:" + ReadyCheck.NL + ReadyCheck.NL + "- " + string.Join(ReadyCheck.NL + "- ", missing) + ReadyCheck.NL + ReadyCheck.NL + "Continue to map selection anyway?";
            ItemUiContext.Instance.ShowMessageWindow(text, () =>
            {
                ReadyCheck.Bypass = true;
                try { ctl.ShowNextScreen(); }
                finally { ReadyCheck.Bypass = false; }
            }, () => { }, "NOT READY?", alignment: TextAlignmentOptions.Left);
            return false;
        }
    }
}
