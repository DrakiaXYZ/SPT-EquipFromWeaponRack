using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace DrakiaXYZ.EquipFromWeaponRack.Patches
{
    internal class TagWeaponRackPatch : ModulePatch
    {
        private const float TagHeight = 14f;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EquipItemWindow), nameof(EquipItemWindow.RefreshItemViews));
        }

        [PatchPostfix]
        public static void PatchPostfix(EquipItemWindow __instance)
        {
            // Dogtags are customization options, not items from the stash
            if (__instance._equipmentSlot == EquipmentSlot.Dogtag) return;

            // Guns show their caliber under the name, so keep their tag in the top left. For everything else, put the tag
            // on the right, under the name, so it doesn't overlap the name on the narrow tiles
            bool isGunSlot = __instance._equipmentSlot is EquipmentSlot.FirstPrimaryWeapon or EquipmentSlot.SecondPrimaryWeapon or EquipmentSlot.Holster;
            var imageTagCorner = new Vector2(isGunSlot ? 0f : 1f, 1f);
            var imageTagPosition = new Vector2(0f, isGunSlot ? 0f : -TagHeight);

            var areaStashes = __instance._inventoryController.Inventory.HideoutAreaStashes;

            foreach (var (item, itemView) in __instance._viewList.Views.ToManagedDictionary())
            {
                if (item == null || itemView == null) continue;

                var tagPanel = itemView.transform.Find("TagPanel");
                if (tagPanel == null) continue;

                var tagName = tagPanel.GetComponentInChildren<TextMeshProUGUI>();
                if (tagName == null) continue;

                // The tag is drawn behind the item image by default, move it to just in front. Text only views have no image
                var image = itemView.MainImage;
                if (image != null && image.transform.parent == tagPanel.parent)
                {
                    if (tagPanel.GetSiblingIndex() < image.transform.GetSiblingIndex())
                    {
                        tagPanel.SetSiblingIndex(image.transform.GetSiblingIndex());
                    }

                    // Always set these, the views are pooled and shared between slots
                    var tagTransform = tagPanel.RectTransform();
                    tagTransform.anchorMin = imageTagCorner;
                    tagTransform.anchorMax = imageTagCorner;
                    tagTransform.pivot = imageTagCorner;
                    tagTransform.anchoredPosition = imageTagPosition;
                }

                tagName.text = GetLabel(item, areaStashes);
                tagPanel.gameObject.SetActive(true);

                tagPanel.RectTransform().sizeDelta = new Vector2(Mathf.Max(60f, tagName.preferredWidth + 12f), TagHeight);
            }
        }

        private static string GetLabel(Item item, Il2CppSystem.Collections.Generic.Dictionary<EAreaType, CompoundItem> areaStashes)
        {
            if (IsInArea(item, areaStashes, EAreaType.WeaponStand) || IsInArea(item, areaStashes, EAreaType.WeaponStandSecondary)) return "Rack";
            if (IsInArea(item, areaStashes, EAreaType.EquipmentPresetsStand)) return "Mannequin";

            return "Stash";
        }

        private static bool IsInArea(Item item, Il2CppSystem.Collections.Generic.Dictionary<EAreaType, CompoundItem> areaStashes, EAreaType area)
        {
            return areaStashes != null && areaStashes.ContainsKey(area) && item.IsChildOf(areaStashes[area]);
        }
    }
}
