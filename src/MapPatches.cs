using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace SilksongStitchedMaps
{
    [HarmonyPatch(typeof(GameMap))]
    internal static class MapPatches
    {
        [HarmonyPrefix, HarmonyPatch(nameof(GameMap.WorldMap))]
        private static void Open(GameMap __instance) => MapView.Begin(__instance);

        [HarmonyFinalizer, HarmonyPatch(nameof(GameMap.WorldMap))]
        private static void OnFailure(GameMap __instance, Exception? __exception)
        {
            if (__exception != null) MapView.Close(__instance);
        }

        [HarmonyPostfix, HarmonyPatch("EnableUnlockedAreas")]
        private static void Areas(GameMap __instance, MapZone? setCurrent)
        {
            if (!setCurrent.HasValue) MapView.For(__instance)?.Show();
        }

        [HarmonyPostfix, HarmonyPatch(nameof(GameMap.PositionCompassAndCorpse))]
        private static void Compass(GameMap __instance, GameObject ___compassIcon, ref bool ___displayingCompass)
        {
            // Islands without a world position would put the compass over unrelated rooms.
            if (MapView.For(__instance)?.Layout.HideCompass != true) return;
            ___displayingCompass = false;
            ___compassIcon.SetActive(false);
        }

        [HarmonyPostfix, HarmonyPatch(nameof(GameMap.SetupMapMarkers))]
        private static void Markers(GameMap __instance, GameObject[] ___mapMarkerTemplates) =>
            MapView.For(__instance)?.Markers.Refresh(___mapMarkerTemplates);

        [HarmonyPostfix, HarmonyPatch("CalculateMapScrollBounds")]
        private static void BoundsForIslands(GameMap __instance, Bounds ___mapMarkerScrollArea,
            ref Bounds ___MapMarkerBounds, ref Bounds ___ZoomedBounds,
            ref float ___panMinX, ref float ___panMaxX, ref float ___panMinY, ref float ___panMaxY)
        {
            var view = MapView.For(__instance);
            if (view == null || view.Layout.Islands.Count == 0) return;
            ___ZoomedBounds = view.Layout.Expand(ref ___MapMarkerBounds, ___mapMarkerScrollArea, view.Markers.Store);
            ___panMinX = ___ZoomedBounds.min.x;
            ___panMaxX = ___ZoomedBounds.max.x;
            ___panMinY = ___ZoomedBounds.min.y;
            ___panMaxY = ___ZoomedBounds.max.y;
        }

        [HarmonyPostfix, HarmonyPatch(nameof(GameMap.GetZoomPosition))]
        private static void Focus(GameMap __instance, MapZone mapZone, ref Vector2 __result)
        {
            var view = MapView.For(__instance);
            if (view != null && OverviewLayout.Zoom(view.Layout, mapZone) is Vector2 target)
                __result = target;
        }

        [HarmonyPrefix, HarmonyPatch(nameof(GameMap.TryOpenQuickMap))]
        private static void QuickMap(GameMap __instance) => MapView.Close(__instance);

        [HarmonyPrefix, HarmonyPatch(nameof(GameMap.SetIsZoomed))]
        private static void Zoom(GameMap __instance, bool isZoomed)
        {
            if (!isZoomed) MapView.Close(__instance);
        }

        [HarmonyPostfix, HarmonyPatch("OnDisable")]
        private static void Disable(GameMap __instance) => MapView.Close(__instance);
    }

    [HarmonyPatch(typeof(InventoryMapManager), "OnDisable")]
    internal static class PanePatch
    {
        private static void Prefix(GameMap ___gameMap)
        {
            OverviewView.Close();
            MapView.Close(___gameMap);
        }
    }

    // Keep the quick map and the game's compass eligibility checks native.
    [HarmonyPatch]
    internal static class DetailedMapBranches
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GameMap), "EnableUnlockedAreas");
            yield return AccessTools.Method(typeof(GameMap), "CalculateMapScrollBounds");
            yield return AccessTools.Method(typeof(GameMap), nameof(GameMap.SetupMapMarkers));
        }

        private static bool IsIsolated(GameMap map, out GameMapIsolatedSceneGroup? group)
        {
            if (MapView.For(map) == null) return map.IsOnIslandMap(out group);
            group = null;
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var original = AccessTools.Method(typeof(GameMap), nameof(GameMap.IsOnIslandMap),
                new[] { typeof(GameMapIsolatedSceneGroup).MakeByRefType() });
            return ReplaceCalls(instructions, original, AccessTools.Method(typeof(DetailedMapBranches), nameof(IsIsolated)),
                __originalMethod.Name == "CalculateMapScrollBounds" ? 2 : 1);
        }

        internal static IEnumerable<CodeInstruction> ReplaceCalls(IEnumerable<CodeInstruction> instructions,
            MethodInfo original, MethodInfo replacement, int expected)
        {
            int count = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(original))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }
                yield return instruction;
            }
            if (count != expected)
                throw new InvalidOperationException($"Unexpected call count for {original.Name}: {count}");
        }
    }
}
