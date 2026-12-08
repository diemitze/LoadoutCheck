using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace LoadoutCheck
{
    [HarmonyPatch(typeof(ItemView), nameof(ItemView.NewItemView))]
    internal static class ItemBadgePatch
    {
        private const string RootName = "LC_Badges";

        [HarmonyPostfix]
        private static void Postfix(ItemView __instance, Item item)
        {
            if (!(__instance is GridItemView)) return;

            // item views are pooled, so a reused one may still carry the last item's badges
            var old = __instance.transform.Find(RootName);
            if (old != null) Object.Destroy(old.gameObject);

            if (!Plugin.ShowBadges.Value || item == null) return;

            var tags = MedTags.Of(item);
            if (tags == Tag.None) return;

            var root = new GameObject(RootName, typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(__instance.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(2f, -16f);
            rt.sizeDelta = Vector2.zero;

            float size = Plugin.BadgeSize.Value;
            float x = 0f;
            int shown = 0;
            foreach (var tag in MedTags.Order)
            {
                if ((tags & tag) == 0) continue;
                // a 1x1 cell only fits three; top-left under the name keeps the HP and count text readable
                if (++shown > 3) break;

                var go = new GameObject(tag.ToString(), typeof(RectTransform), typeof(Image));
                var irt = (RectTransform)go.transform;
                irt.SetParent(rt, false);
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 1f);
                irt.sizeDelta = new Vector2(size, size);
                irt.anchoredPosition = new Vector2(x, 0f);

                var img = go.GetComponent<Image>();
                img.sprite = Icons.Get(tag);
                img.raycastTarget = false;
                x += size + 1f;
            }
        }
    }
}
