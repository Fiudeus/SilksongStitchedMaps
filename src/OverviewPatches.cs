using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Direction = InventoryItemManager.SelectionDirection;

namespace SilksongStitchedMaps
{
    [HarmonyPatch(typeof(InventoryWideMap))]
    internal static class OverviewPatches
    {
        [HarmonyPrefix, HarmonyPatch(nameof(InventoryWideMap.UpdatePositions))]
        private static void Open(InventoryWideMap __instance) => OverviewView.Open(__instance);

        [HarmonyPostfix, HarmonyPatch(nameof(InventoryWideMap.UpdatePositions))]
        private static void Icons(InventoryWideMap __instance, Transform ___compassIcon, Transform ___corpseIcon)
        {
            var view = OverviewView.Current;
            if (view?.Wide == __instance) view.PlaceIcons(___compassIcon, ___corpseIcon);
        }

        [HarmonyPostfix, HarmonyPatch(nameof(InventoryWideMap.PositionOffset), MethodType.Getter)]
        private static void Center(InventoryWideMap __instance, ref Vector2 __result)
        {
            var view = OverviewView.Current;
            if (view?.Wide == __instance) __result = view.Offset;
        }
    }

    [HarmonyPatch(typeof(InventoryItemWideMapZone))]
    internal static class RegionPatches
    {
        [HarmonyPrefix, HarmonyPatch(nameof(InventoryItemWideMapZone.IsUnlocked), MethodType.Getter)]
        private static bool Unlock(InventoryItemWideMapZone __instance, ref bool __result)
        {
            var view = OverviewView.Current;
            if (view == null || __instance.transform.parent != view.Wide.transform) return true;
            __result = view.Unlocked(__instance);
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(nameof(InventoryItemWideMapZone.GetNextSelectable))]
        private static void Connect(InventoryItemWideMapZone __instance, Direction direction,
            ref InventoryItemSelectable? __result)
        {
            if (__result && __result.gameObject.activeSelf) return;
            var view = OverviewView.Current;
            if (view == null || __instance.transform.parent != view.Wide.transform ||
                view.Layout.Islands.Count == 0) return;

            // The original east coast has no right-hand link. Preserve existing mainland links.
            if (direction == Direction.Right && __instance != view.Sea)
                __result = view.Sea;
            else if (direction == Direction.Left && __instance == view.Sea)
                __result = view.EasternmostMainland();
        }
    }

    [HarmonyPatch(typeof(InventoryMapManager))]
    internal static class RegionZoomPatches
    {
        // ZoomIn otherwise overwrites the selected region with Pharloom Bay on every island.
        [HarmonyTranspiler, HarmonyPatch(nameof(InventoryMapManager.ZoomIn))]
        private static IEnumerable<CodeInstruction> KeepSelection(IEnumerable<CodeInstruction> instructions) =>
            DetailedMapBranches.ReplaceCalls(instructions,
                AccessTools.Method(typeof(GameMap), nameof(GameMap.IsOnIslandMap), Type.EmptyTypes),
                AccessTools.Method(typeof(RegionZoomPatches), nameof(UseNativeIslandZoom)), 1);

        private static bool UseNativeIslandZoom(GameMap map) =>
            MapView.For(map) == null && map.IsOnIslandMap();

        [HarmonyPostfix, HarmonyPatch("GetClosestSelectable")]
        private static void SelectSea(GameMap ___gameMap, ref InventoryItemSelectable __result)
        {
            var overview = OverviewView.Current;
            var view = MapView.For(___gameMap);
            if (overview == null || view == null || overview.Map != ___gameMap) return;
            // ZoomOutRoutine has already reset the scale, but still has the detailed position.
            Vector2 center = -(Vector2)___gameMap.transform.localPosition / OverviewLayout.DetailScale;
            if (OverviewLayout.OverSea(view.Layout, center)) __result = overview.Sea;
        }
    }
}
