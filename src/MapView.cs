using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    // One detailed inventory view. The quick map reuses the same GameMap object.
    internal sealed class MapView
    {
        internal static MapView? Current { get; private set; }

        private readonly GameMap map;
        private readonly List<(Island island, Transform group, Vector3 original)> groups =
            new List<(Island, Transform, Vector3)>();
        internal readonly IslandMarkers Markers;
        internal MapLayout Layout => Markers.Store.Layout;
        internal PanLimits? Pan;

        private MapView(GameMap map, IslandMarkers markers)
        {
            this.map = map;
            Markers = markers;
        }

        internal static MapView? For(GameMap map) =>
            Current != null && ReferenceEquals(Current.map, map) ? Current : null;

        internal static MapLayout? ReadLayout(GameMap map)
        {
            // The escape scene has no room in the Galleon map group.
            if (GameManager.UnsafeInstance?.sceneName == "Bay_Ship_Escape") return null;

            map.UpdateCurrentScene();
            string? origin = map.IsOnIslandMap(out var here, checkUnlocked: false, out _) ? here.name : null;
            bool restricted = CollectableItemManager.IsInHiddenMode() ||
                              map.IsLostInAbyssPreMap() || map.IsLostInAbyssPostMap();
            return MapLayout.Select(PlayerData.instance, restricted, origin);
        }

        internal static void Begin(GameMap map)
        {
            Close();
            var layout = ReadLayout(map);
            if (layout == null) return;

            var view = new MapView(map, new IslandMarkers(map.transform, new MarkerStore(PlayerData.instance, layout)));
            foreach (var island in layout.Islands)
            {
                var group = map.transform.Find(island.Path);
                if (!group || !group.GetComponent<GameMapIsolatedSceneGroup>()) return;
                view.groups.Add((island, group, group.localPosition));
            }
            Current = view;
        }

        internal void Show()
        {
            // Let the game decide parent visibility and every room's state.
            foreach (var (island, group, original) in groups)
            {
                if (!group.parent.gameObject.activeSelf) continue;
                Vector2 point = island.ToWorld(original);
                group.localPosition = new Vector3(point.x, point.y, original.z);
                group.gameObject.SetActive(true);
            }
            // WorldMap calls PositionCompassAndCorpse immediately afterwards.
        }

        internal static void Close(GameMap? owner = null)
        {
            var view = Current;
            if (view == null || (!ReferenceEquals(owner, null) && !ReferenceEquals(view.map, owner))) return;
            Current = null;
            view.Markers.Dispose();
            foreach (var (_, group, original) in view.groups)
            {
                if (!group) continue;
                group.localPosition = original;
                group.gameObject.SetActive(false);
            }
            if (view.Layout.Focus != null && !view.Layout.HideCompass && view.map && view.map.isActiveAndEnabled)
                view.map.UpdateCurrentScene();
        }
    }
}
