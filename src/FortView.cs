using UnityEngine;

namespace SilksongStitchedMaps
{
    // One detailed inventory view. The quick map reuses the same GameMap object.
    internal sealed class FortView
    {
        internal static FortView? Current { get; private set; }

        private readonly GameMap map;
        private readonly Transform group;
        private readonly Vector3 original;
        internal readonly bool FromIsland;
        internal readonly bool HideCompass;
        internal readonly bool IncludesFort;
        internal readonly FortMarkers Markers;

        private FortView(GameMap map, Transform group, GameMapIsolatedSceneGroup? origin, DetailedMap mode, PlayerData data)
        {
            this.map = map;
            this.group = group;
            original = group.localPosition;
            IncludesFort = mode == DetailedMap.WithFort;
            FromIsland = origin != null;
            HideCompass = origin != null && (!IncludesFort || origin.transform != group);
            Markers = new FortMarkers(map.transform, new MarkerStore(data));
        }

        internal static FortView? For(GameMap map) =>
            Current != null && ReferenceEquals(Current.map, map) ? Current : null;

        internal static FortView? WithFort(GameMap map) =>
            For(map) is { IncludesFort: true } view ? view : null;

        internal static void Begin(GameMap map)
        {
            Close();
            var data = PlayerData.instance;
            map.UpdateCurrentScene();
            bool isolated = map.IsOnIslandMap(out var here, checkUnlocked: false, out _);
            bool restricted = CollectableItemManager.IsInHiddenMode() ||
                              map.IsLostInAbyssPreMap() || map.IsLostInAbyssPostMap();
            var mode = FortLayout.Select(data, restricted, isolated);
            if (mode == DetailedMap.Native) return;

            var group = map.transform.Find(FortLayout.Name + "/" + FortLayout.Name);
            if (!group || !group.GetComponent<GameMapIsolatedSceneGroup>()) return;
            Current = new FortView(map, group, here, mode, data);
        }

        internal void Show()
        {
            // Let the game decide parent visibility and every room's state.
            if (!group.parent.gameObject.activeSelf) return;
            Vector2 point = FortLayout.ToWorld(original);
            group.localPosition = new Vector3(point.x, point.y, original.z);
            group.gameObject.SetActive(true);
            // WorldMap calls PositionCompassAndCorpse immediately afterwards.
        }

        internal static void Close(GameMap? owner = null)
        {
            var view = Current;
            if (view == null || (!ReferenceEquals(owner, null) && !ReferenceEquals(view.map, owner))) return;
            Current = null;
            view.Markers.Dispose();
            if (!view.IncludesFort || !view.group) return;
            view.group.localPosition = view.original;
            view.group.gameObject.SetActive(false);
            if (view.FromIsland && !view.HideCompass && view.map && view.map.isActiveAndEnabled)
                view.map.UpdateCurrentScene();
        }
    }
}
