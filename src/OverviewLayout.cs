using GlobalEnums;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal static class OverviewLayout
    {
        internal const float DetailScale = 1.15f;

        // The artwork's pivot is the center of the localized region name.
        internal static readonly Vector2 SeaPosition = new Vector2(10.02f, 0f);

        internal static Vector2 Icon(Island island)
        {
            // Project the fixed archipelago into the tile, keeping the name legible.
            Vector2 point = island.Center;
            float x = Mathf.Clamp((point.x - 32.4f) * .17f, -1.32f, 1.32f);
            float y = Mathf.Clamp((point.y + 1.3f) * .17f, -2f, 2f);
            if (Mathf.Abs(y) < .56f) y = y < 0 ? -.56f : .56f;
            return SeaPosition + new Vector2(x, y);
        }

        // The native Undersea tile covers these four zones. Pharloom Bay is a mainland tile.
        internal static bool IsSea(MapZone zone) =>
            zone == MapZone.CORAL_CAVERNS || zone == MapZone.KELP_FOREST ||
            zone == MapZone.BAY_FORT || zone == MapZone.UNDERSEA;

        private static Bounds Extent(MapLayout layout)
        {
            var bounds = layout.Islands[0].Area;
            for (int i = 1; i < layout.Islands.Count; i++)
                bounds.Encapsulate(layout.Islands[i].Area);
            return bounds;
        }

        internal static Vector2? Zoom(MapLayout layout, MapZone zone)
        {
            if (!IsSea(zone) || layout.Islands.Count == 0) return null;
            var center = layout.Focus?.Center ?? (Vector2)Extent(layout).center;
            return -center * DetailScale;
        }

        internal static bool OverSea(MapLayout layout, Vector2 center)
        {
            if (layout.Islands.Count == 0) return false;
            if (layout.At(center) != null) return true;
            // Panning stops a half viewport short of the eastern edge.
            // Include the open water between islands, east of Pharloom Bay.
            var bounds = Extent(layout);
            return center.x >= 25f && center.y >= bounds.min.y && center.y <= bounds.max.y;
        }
    }
}
