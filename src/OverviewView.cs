using GlobalEnums;
using UnityEngine;

namespace SilksongStitchedMaps
{
    // One inventory pane lifetime. The native wide map survives zoom and pane changes.
    internal sealed class OverviewView
    {
        internal static OverviewView? Current { get; private set; }

        internal readonly InventoryWideMap Wide;
        internal readonly InventoryItemWideMapZone Sea;
        internal readonly GameMap Map;
        internal readonly MapLayout Layout;
        internal readonly Vector2 Offset;
        private readonly SpriteRenderer seaRenderer;
        private readonly Sprite originalSprite;
        private readonly Vector3 seaPosition;

        private OverviewView(InventoryWideMap wide, GameMap map, MapLayout layout,
            InventoryItemWideMapZone sea, SpriteRenderer renderer)
        {
            Wide = wide;
            Map = map;
            Layout = layout;
            Sea = sea;
            seaRenderer = renderer;
            originalSprite = renderer.sprite;
            seaPosition = sea.transform.localPosition;
            if (layout.Islands.Count == 0) return;

            var center = OverviewLayout.SeaPosition;
            var art = SeaSprite.Get();
            if (art) renderer.sprite = art;
            sea.transform.localPosition = new Vector3(center.x, center.y, seaPosition.z);

            // The prefab's overview scale is 1.34. Center the unlocked span, including the sea.
            float west = center.x + renderer.sprite.bounds.min.x;
            float east = center.x + renderer.sprite.bounds.max.x;
            foreach (var zone in wide.DefaultSelectables)
            {
                if (zone == sea || !Unlocked(zone)) continue;
                var sprite = zone.GetComponent<SpriteRenderer>();
                if (sprite && sprite.sprite)
                    west = Mathf.Min(west, zone.transform.localPosition.x + sprite.sprite.bounds.min.x);
            }
            Offset = new Vector2(-(west + east) * .5f * 1.34f, .3f);
        }

        internal static void Open(InventoryWideMap wide)
        {
            Close();
            var map = GameManager.UnsafeInstance?.gameMap;
            if (!map) return;
            var layout = MapView.ReadLayout(map);
            if (layout == null) return;
            foreach (var zone in wide.DefaultSelectables)
            {
                if (zone.ZoomToZone != MapZone.UNDERSEA) continue;
                var renderer = zone.GetComponent<SpriteRenderer>();
                if (renderer && renderer.sprite) Current = new OverviewView(wide, map, layout, zone, renderer);
                return;
            }
        }

        internal static void Close()
        {
            var view = Current;
            Current = null;
            if (view == null || !view.Sea) return;
            view.Sea.transform.localPosition = view.seaPosition;
            if (view.seaRenderer) view.seaRenderer.sprite = view.originalSprite;
        }

        internal bool Unlocked(InventoryItemWideMapZone zone)
        {
            if (zone == Sea) return Layout.Islands.Count > 0;
            foreach (var id in zone.EnumerateMapZones())
                if (Map.HasAnyMapForZone(id)) return true;
            return false;
        }

        internal InventoryItemWideMapZone? EasternmostMainland()
        {
            InventoryItemWideMapZone? best = null;
            foreach (var zone in Wide.DefaultSelectables)
            {
                if (zone == Sea || !zone.gameObject.activeSelf || !Unlocked(zone)) continue;
                if (!best || zone.transform.localPosition.x > best.transform.localPosition.x)
                    best = zone;
            }
            return best;
        }

        internal void PlaceIcons(Transform compass, Transform corpse)
        {
            if (Layout.HideCompass || Layout.Focus != null)
                PlaceIcon(compass, Layout.HideCompass ? null : Layout.Focus);

            if (!corpse || !corpse.gameObject.activeSelf || !OverviewLayout.IsSea(Map.GetCorpseMapZone())) return;
            string scene = PlayerData.instance.HeroCorpseScene;
            foreach (var island in Layout.Islands)
            {
                if (!Map.transform.Find(island.Path + "/" + scene)) continue;
                PlaceIcon(corpse, island);
                return;
            }
            PlaceIcon(corpse, null);
        }

        private void PlaceIcon(Transform icon, Island? island)
        {
            if (!icon || !icon.gameObject.activeSelf) return;
            if (island == null)
            {
                icon.gameObject.SetActive(false);
                return;
            }
            var point = OverviewLayout.Icon(island);
            icon.localPosition = new Vector3(point.x, point.y, icon.localPosition.z);
        }
    }
}
