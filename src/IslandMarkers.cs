using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal sealed class IslandMarkers
    {
        private readonly Transform root;
        private readonly Dictionary<(Island island, int type, int index), GameObject> icons =
            new Dictionary<(Island, int, int), GameObject>();
        private readonly Dictionary<GameObject, Island> colliders = new Dictionary<GameObject, Island>();
        private Island? lastBucket;

        internal MarkerStore Store { get; }

        internal IslandMarkers(Transform root, MarkerStore store)
        {
            this.root = root;
            Store = store;
        }

        internal void Refresh(GameObject[] templates)
        {
            // The native pool may already be full with nine mainland markers per color.
            foreach (var pair in icons)
                if (pair.Key.index >= Store[pair.Key.island][pair.Key.type].List.Count)
                    pair.Value.SetActive(false);

            foreach (var island in Store.Layout.Islands)
            {
                var bucket = Store[island];
                for (int type = 0; type < templates.Length && type < bucket.Length; type++)
                {
                    var points = bucket[type].List;
                    for (int i = 0; i < points.Count && i < MarkerStore.IslandLimit; i++)
                    {
                        var icon = GetIcon(island, type, i, templates[type]);
                        var point = island.ToWorld(points[i]);
                        icon.transform.localPosition = new Vector3(point.x, point.y, icon.transform.localPosition.z);
                        icon.SetActive(true);
                    }
                }
            }
        }

        private GameObject GetIcon(Island island, int type, int index, GameObject template)
        {
            var key = (island, type, index);
            if (icons.TryGetValue(key, out var icon)) return icon;
            icon = Object.Instantiate(template, template.transform.parent);
            var marker = icon.GetComponentInChildren<InvMarker>(true);
            marker.Colour = (MapMarkerMenu.MarkerTypes)type;
            marker.Index = index;
            colliders.Add(marker.gameObject, island);
            icons.Add(key, icon);
            return icon;
        }

        internal Island? Target(MapMarkerMenu menu)
        {
            // Removal follows the actual collider, even at the edge of an island.
            if (Store.Layout.Islands.Count == 0) return null;
            var hits = menu.collidingMarkers;
            if (hits.Count > 0)
                return colliders.TryGetValue(hits[hits.Count - 1], out var island) ? island : null;
            return Store.Layout.At(root.InverseTransformPoint(menu.placementBox.transform.position));
        }

        internal bool ChangedBucket(MapMarkerMenu menu)
        {
            var island = Target(menu);
            if (lastBucket == island) return false;
            lastBucket = island;
            return true;
        }

        internal void Dispose()
        {
            foreach (var icon in icons.Values)
            {
                if (!icon) continue;
                icon.SetActive(false);
                Object.Destroy(icon);
            }
        }
    }
}
