using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SilksongStitchedMaps
{
    [HarmonyPatch(typeof(MapMarkerMenu))]
    internal static class MarkerPatches
    {
        private static readonly Action<MapMarkerMenu> UpdateAmounts =
            AccessTools.MethodDelegate<Action<MapMarkerMenu>>(AccessTools.Method(typeof(MapMarkerMenu), "UpdateAmounts"));

        [HarmonyPrefix, HarmonyPatch("GetMarkerList")]
        private static bool SelectList(MapMarkerMenu __instance, GameMap ___gameMap, int markerTypeIndex,
            ref int spareCount, ref List<Vector2> __result)
        {
            var view = MapView.For(___gameMap);
            if (view == null) return true;
            var island = view.Markers.Target(__instance);
            __result = view.Markers.Store.List(markerTypeIndex, island, out spareCount);
            return false;
        }

        [HarmonyPostfix, HarmonyPatch("Update")]
        private static void RefreshCounts(MapMarkerMenu __instance, GameMap ___gameMap, bool ___inPlacementMode)
        {
            if (___inPlacementMode && MapView.For(___gameMap)?.Markers.ChangedBucket(__instance) == true)
                UpdateAmounts(__instance);
        }

        // Keep vanilla limits, feedback and refresh order. Convert before the list write.
        [HarmonyTranspiler, HarmonyPatch("PlaceMarker")]
        private static IEnumerable<CodeInstruction> Placement(IEnumerable<CodeInstruction> instructions) =>
            DetailedMapBranches.ReplaceCalls(instructions,
                AccessTools.Method(typeof(List<Vector2>), nameof(List<Vector2>.Add)),
                AccessTools.Method(typeof(MarkerPatches), nameof(Add)), 1);

        private static void Add(List<Vector2> list, Vector2 position)
        {
            var view = MapView.Current;
            if (view == null) list.Add(position);
            else view.Markers.Store.Add(list, position);
        }
    }
}
