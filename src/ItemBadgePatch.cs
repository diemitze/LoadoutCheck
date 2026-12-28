using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace LoadoutCheck
{
    // item views are pooled, so badges have to go when one is returned, not only when it is reused
    [HarmonyPatch(typeof(ItemView), nameof(ItemView.Kill))]
    internal static class ItemBadgeKillPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ItemView __instance) => ItemBadgePatch.Clear(__instance);
    }

    [HarmonyPatch(typeof(ItemView), nameof(ItemView.NewItemView))]
    internal static class ItemBadgePatch
    {
        private const string RootName = "LC_Badges";

        internal static void Clear(ItemView view)
        {
            var t = view.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i);
                if (child.name != RootName) continue;
                // Destroy is deferred, detach now so nothing finds or shows it this frame
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }
        }

        // searched on demand: keeping references to badge objects can crash the after-raid asset unload
        internal static void ApplyVisibility()
        {
            foreach (var rt in Resources.FindObjectsOfTypeAll<RectTransform>())
                if (rt.name == RootName) rt.gameObject.SetActive(Plugin.ShowBadges.Value);
        }

        [HarmonyPostfix]
        private static void Postfix(ItemView __instance, Item item)
        {
            if (__instance.TryCast<GridItemView>() == null) return;

            Clear(__instance);

            if (item == null) return;

            var tags = MedTags.Of(item);
            if (tags == Tag.None) return;

            var root = new GameObject(RootName);
            var rt = root.AddComponent<RectTransform>();
            rt.SetParent(__instance.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(2f, -16f);
            rt.sizeDelta = Vector2.zero;
            root.SetActive(Plugin.ShowBadges.Value);

            float size = Plugin.BadgeSize.Value;
            float x = 0f;
            int shown = 0;
            foreach (var tag in MedTags.Order)
            {
                if ((tags & tag) == 0) continue;
                // a 1x1 cell only fits three; top-left under the name keeps the HP and count text readable
                if (++shown > 3) break;

                var go = new GameObject(tag.ToString());
                var irt = go.AddComponent<RectTransform>();
                irt.SetParent(rt, false);
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 1f);
                irt.sizeDelta = new Vector2(size, size);
                irt.anchoredPosition = new Vector2(x, 0f);

                var img = go.AddComponent<Image>();
                img.sprite = Icons.Get(tag);
                img.raycastTarget = false;
                x += size + 1f;
            }
        }
    }
}
