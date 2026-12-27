using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal sealed class FortMarkers
    {
        private readonly Transform root;
        private readonly Dictionary<(int type, int index), GameObject> icons =
            new Dictionary<(int, int), GameObject>();
        private readonly HashSet<GameObject> colliders = new HashSet<GameObject>();
        private bool? lastBucket;

        internal MarkerStore Store { get; }

        internal FortMarkers(Transform root, MarkerStore store)
        {
            this.root = root;
            Store = store;
        }

        internal void Refresh(GameObject[] templates)
        {
            // The native pool may already be full with nine mainland markers per color.
            foreach (var pair in icons)
                if (pair.Key.index >= Store.Fort[pair.Key.type].List.Count)
                    pair.Value.SetActive(false);

            for (int type = 0; type < templates.Length && type < Store.Fort.Length; type++)
            {
                var points = Store.Fort[type].List;
                for (int i = 0; i < points.Count && i < MarkerStore.FortLimit; i++)
                {
                    if (!icons.TryGetValue((type, i), out var icon))
                    {
                        var template = templates[type];
                        icon = Object.Instantiate(template, template.transform.parent);
                        var marker = icon.GetComponentInChildren<InvMarker>(true);
                        marker.Colour = (MapMarkerMenu.MarkerTypes)type;
                        marker.Index = i;
                        colliders.Add(marker.gameObject);
                        icons.Add((type, i), icon);
                    }

                    var point = FortLayout.ToWorld(points[i]);
                    icon.transform.localPosition = new Vector3(point.x, point.y, icon.transform.localPosition.z);
                    icon.SetActive(true);
                }
            }
        }

        internal bool TargetsFort(MapMarkerMenu menu)
        {
            // Removal follows the actual collider, even at the edge of the fort.
            var hits = menu.collidingMarkers;
            if (hits.Count > 0) return colliders.Contains(hits[hits.Count - 1]);
            return FortLayout.Contains(root.InverseTransformPoint(menu.placementBox.transform.position));
        }

        internal bool ChangedBucket(MapMarkerMenu menu)
        {
            bool fort = TargetsFort(menu);
            if (lastBucket == fort) return false;
            lastBucket = fort;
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
