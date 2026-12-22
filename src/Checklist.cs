using System;
using System.Collections.Generic;
using System.Linq;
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
                var secure = new HashSet<IntPtr>();
                var secureItem = inv.Equipment.GetSlot(EquipmentSlot.SecuredContainer)?.ContainedItem;
                if (secureItem != null)
                    foreach (var i in ToManaged(ItemExtensions.GetAllItems(secureItem))) secure.Add(i.Pointer);

                var usable = ToManaged(inv.GetPlayerItems(EPlayerItems.Equipment)).Where(i => !secure.Contains(i.Pointer)).ToList();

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
                Plugin.Logger.LogWarning("Loadout check failed: " + e.Message);
                missing.Clear();
            }
            return missing;
        }

        // il2cpp enumerables can't be foreach'd, an il2cpp List can be indexed
        private static List<Item> ToManaged(Il2CppSystem.Collections.Generic.IEnumerable<Item> source)
        {
            var copy = new Il2CppSystem.Collections.Generic.List<Item>(source);
            var list = new List<Item>(copy.Count);
            for (int i = 0; i < copy.Count; i++) list.Add(copy[i]);
            return list;
        }

        private static void Need(List<string> missing, HashSet<Tag> have, Tag tag, string text)
        {
            if (!have.Contains(tag)) missing.Add(text);
        }

        private static void Ammo(List<string> missing, Inventory inv, List<Item> usable)
        {
            var guns = new[] { EquipmentSlot.FirstPrimaryWeapon, EquipmentSlot.SecondPrimaryWeapon, EquipmentSlot.Holster }
                .Select(s => inv.Equipment.GetSlot(s)?.ContainedItem?.TryCast<Weapon>())
                .Where(w => w != null)
                .ToList();

            if (guns.Count == 0)
            {
                missing.Add("A weapon");
                return;
            }

            var ammoByCaliber = new Dictionary<string, int>();
            foreach (var a in usable.Select(i => i.TryCast<Ammo>()).Where(a => a != null))
                ammoByCaliber[a.Caliber] = (ammoByCaliber.TryGetValue(a.Caliber, out var n) ? n : 0) + a.StackObjectsCount;

            foreach (var gun in guns.GroupBy(g => g.AmmoCaliber).Select(g => g.First()))
            {
                ammoByCaliber.TryGetValue(gun.AmmoCaliber, out var have);
                if (have < Plugin.MinAmmo.Value)
                    missing.Add($"Ammo for {LocalizationExtensions.Localized(gun.ShortName, (string)null)} ({have} of {Plugin.MinAmmo.Value})");
            }
        }
    }

    // NEXT on the side selection screen leads to the map list, so this is the last
    // stop before picking a map. Scav raids are never checked.
    // ShowNextScreen is inlined into the button handler, so the handler is what gets patched.
    [HarmonyPatch(typeof(MatchMakerSideSelectionScreen), nameof(MatchMakerSideSelectionScreen._Awake_b__42_5))]
    internal static class SideNextPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(MatchMakerSideSelectionScreen __instance)
        {
            if (ReadyCheck.Bypass || !Plugin.AskBeforeRaid.Value) return true;
            // RaidSettings.Side is only written inside the handler, read the screen's selection
            if (__instance._sideType != ESideType.Pmc) return true;

            var ctl = __instance.ScreenController;
            if (ctl == null) return true;

            var missing = ReadyCheck.Missing(ctl.Session);
            if (missing.Count == 0 || ItemUiContext.Instance == null) return true;

            var text = "You are missing:" + ReadyCheck.NL + ReadyCheck.NL + "- " + string.Join(ReadyCheck.NL + "- ", missing) + ReadyCheck.NL + ReadyCheck.NL + "Continue to map selection anyway?";
            Action accept = () =>
            {
                ReadyCheck.Bypass = true;
                try { __instance._Awake_b__42_5(); }
                finally { ReadyCheck.Bypass = false; }
            };
            Action cancel = () => { };
            ItemUiContext.Instance.ShowMessageWindow(text, accept, cancel, "NOT READY?", 0f, false, TextAlignmentOptions.Left, false, false);
            return false;
        }
    }
}
