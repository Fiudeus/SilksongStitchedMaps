using System;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal enum DetailedMap { Native, Mainland, WithFort }

    internal static class FortLayout
    {
        internal const string Name = "Bay_Fort";
        // GameMap units. The sprite rectangle includes asymmetric transparent padding.
        private static readonly Vector2 Offset = new Vector2(37.72f, -4.15f)
                                              - new Vector2(35.262018f, 3.840671f);

        // Room artwork plus a small margin for the dock and the marker cursor.
        // Using the full sprite rectangle would also capture neighboring islands.
        private static readonly Rect Area = Rect.MinMaxRect(33.25f, -7.73f, 41.28f, -.62f);
        internal static Vector2 Center => Area.center;

        internal static DetailedMap Select(PlayerData data, bool restricted, bool fromIsland)
        {
            if (restricted) return DetailedMap.Native;
            if (data.HasBayFortMap || data.mapAllRooms) return DetailedMap.WithFort;
            return fromIsland ? DetailedMap.Mainland : DetailedMap.Native;
        }

        internal static Vector2 ToWorld(Vector2 native) => native + Offset;
        internal static Vector2 ToNative(Vector2 world) => world - Offset;
        internal static bool Contains(Vector2 world) => Area.Contains(world);

        // The game pans the map under a fixed cursor, so its bounds are reflected.
        internal static Bounds Expand(ref Bounds markers, Bounds viewport, MarkerStore? store = null)
        {
            var combined = new Bounds(viewport.center - (Vector3)Center, Area.size);
            if (markers.size.x > 0 || markers.size.y > 0)
                combined.Encapsulate(markers);
            if (store != null)
            {
                foreach (var color in store.Fort)
                    foreach (var point in color.List)
                        combined.Encapsulate(viewport.center - (Vector3)ToWorld(point));
            }

            markers = combined;
            var size = combined.size - viewport.size;
            return new Bounds(combined.center, new Vector3(Math.Max(0, size.x), Math.Max(0, size.y)));
        }
    }
}
