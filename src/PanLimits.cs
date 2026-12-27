using System;
using UnityEngine;

namespace SilksongStitchedMaps
{
    // GameMap moves under a fixed cursor. All bounds below describe map translations.
    internal readonly struct PanLimits
    {
        internal readonly Bounds Markers;
        internal readonly Bounds Zoomed;
        private readonly Bounds sea;
        private readonly Vector2 halfWindow;
        private readonly float extension;

        internal PanLimits(MapLayout layout, Bounds mainland, Bounds viewport, MarkerStore? store = null)
        {
            halfWindow = viewport.extents;
            bool hasMainland = mainland.size.x > 0 || mainland.size.y > 0;
            sea = default;
            for (int i = 0; i < layout.Islands.Count; i++)
            {
                var island = layout.Islands[i];
                var area = new Bounds(viewport.center - (Vector3)island.Center, island.Area.size);
                if (i == 0) sea = area;
                else sea.Encapsulate(area);
                if (store == null) continue;
                foreach (var color in store[island])
                    foreach (var point in color.List)
                        sea.Encapsulate(viewport.center - (Vector3)island.ToWorld(point));
            }

            Markers = mainland;
            if (layout.Islands.Count > 0)
            {
                if (hasMainland) Markers.Encapsulate(sea);
                else Markers = sea;
            }
            extension = hasMainland ? mainland.min.x - Markers.min.x : 0f;
            var size = Markers.size - viewport.size;
            Zoomed = new Bounds(Markers.center, new Vector3(Math.Max(0, size.x), Math.Max(0, size.y)));
        }

        // GameMap shrinks the normal bounds before scaling and marker bounds afterwards.
        // Taper only the extra eastern travel at most one unit per vertical unit.
        internal float EastAt(float y, Vector2 scale, bool markerZoom)
        {
            var half = markerZoom ? halfWindow / scale : halfWindow;
            var span = Markers.extents;
            float dx = Mathf.Max(0, span.x - half.x);
            float dy = Mathf.Max(0, span.y - half.y);
            var center = Markers.center;
            float top = Mathf.Max(sea.min.y, center.y - dy);
            float bottom = Mathf.Min(sea.max.y, center.y + dy);
            float outside = Mathf.Max(0, Mathf.Max(top - y / scale.y, y / scale.y - bottom));
            float inset = Mathf.Min(outside, Mathf.Min(extension, 2 * dx));
            return (center.x - dx + inset) * scale.x;
        }
    }
}
