using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DrakiaXYZ.EquipFromWeaponRack.Patches
{
    /// <summary>
    /// GetAvailableItems is inlined into RefreshItemViews, so a patch on it would never run. Add the hideout items
    /// where RefreshItemViews hands the finished list to CreateItemViews instead
    /// </summary>
    internal class EquipItemWindowListPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EquipItemWindow), nameof(EquipItemWindow.CreateItemViews));
        }

        [PatchPrefix]
        public static void PatchPrefix(EquipItemWindow __instance, ref Il2CppSystem.Collections.Generic.IEnumerable<Item> items)
        {
            // Dogtags are customization options, not items from the stash
            if (__instance._equipmentSlot == EquipmentSlot.Dogtag) return;

            var areaStashes = __instance._inventoryController.Inventory.HideoutAreaStashes;
            if (areaStashes == null) return;

            // The game has already filtered its own items, so only the hideout items need to be checked
            var container = __instance._itemAddress.Container;
            var hideoutItems = new List<Item>();
            foreach (var area in new EAreaType[] { EAreaType.WeaponStand, EAreaType.WeaponStandSecondary })
            {
                if (!areaStashes.ContainsKey(area)) continue;

                foreach (var item in areaStashes[area].GetNotMergedItems().ToManagedList())
                {
                    if (CanEquip(container, item)) hideoutItems.Add(item);
                }
            }

            var mannequinSlots = GetMannequinSlots(__instance._equipmentSlot);
            if (mannequinSlots.Length > 0 && areaStashes.ContainsKey(EAreaType.EquipmentPresetsStand))
            {
                foreach (var standSlot in areaStashes[EAreaType.EquipmentPresetsStand].Slots)
                {
                    var mannequin = standSlot.ContainedItem?.TryCast<InventoryEquipment>();
                    if (mannequin == null) continue;

                    // Read the slots directly, GetNotMergedItems skips headwear, face covers, earpieces and eyewear
                    foreach (var slot in mannequinSlots)
                    {
                        var item = mannequin.GetSlot(slot).ContainedItem;
                        if (item != null && CanEquip(container, item)) hideoutItems.Add(item);
                    }
                }
            }

            if (hideoutItems.Count == 0) return;

            var allItems = items.ToManagedList()
                .Concat(hideoutItems)
                .OrderByDescending(item => item.StringTemplateId, StringComparer.Ordinal)
                .ToIl2CppList();
            items = allItems.Cast<Il2CppSystem.Collections.Generic.IEnumerable<Item>>();

            // RefreshItemViews set these up before calling us, using only the stash items
            __instance._placeHolder.SetActive(false);

            var gridParams = GetGridParams(__instance);
            __instance._gridLayoutGroup.constraintCount = Mathf.Clamp(allItems.Count, gridParams.MinColumnsCount, gridParams.MaxColumnsCount);
        }

        private static bool CanEquip(IContainer container, Item item)
        {
            if (!container.CanAccept(item)) return false;

            var weapon = item.TryCast<Weapon>();
            return weapon == null || weapon.MissingVitalParts.ToManagedList().Count == 0;
        }

        /// <summary>
        /// The mannequin slots that can hold items for the given player slot
        /// </summary>
        private static EquipmentSlot[] GetMannequinSlots(EquipmentSlot slot)
        {
            switch (slot)
            {
                // Primary weapons can go in either primary slot
                case EquipmentSlot.FirstPrimaryWeapon:
                case EquipmentSlot.SecondPrimaryWeapon:
                    return new[] { EquipmentSlot.FirstPrimaryWeapon, EquipmentSlot.SecondPrimaryWeapon };

                case EquipmentSlot.Holster:
                case EquipmentSlot.Scabbard:
                case EquipmentSlot.Earpiece:
                case EquipmentSlot.Headwear:
                case EquipmentSlot.FaceCover:
                case EquipmentSlot.ArmorVest:
                case EquipmentSlot.Eyewear:
                case EquipmentSlot.TacticalVest:
                case EquipmentSlot.Backpack:
                    return new[] { slot };

                default:
                    return Array.Empty<EquipmentSlot>();
            }
        }

        // Matches the selection at the start of RefreshItemViews
        private static EquipItemWindow.EquipItemsGridParameters GetGridParams(EquipItemWindow window)
        {
            if (window._isTextOnly) return EquipItemWindow._defaultTextOnlyGridParams;

            return window._equipmentSlot is EquipmentSlot.FirstPrimaryWeapon or EquipmentSlot.SecondPrimaryWeapon
                ? EquipItemWindow._weaponGridParams
                : EquipItemWindow._defaultGridParams;
        }
    }
}
