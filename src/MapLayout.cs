using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal sealed class Island
    {
        internal readonly string Name;
        internal readonly string Path;
        private readonly Vector2 offset;
        private readonly Rect[] regions;
        internal readonly Bounds Area;
        internal Vector2 Center => Area.center;

        internal Island(string parent, string name, Vector2 nativeAnchor, Vector2 worldAnchor, params Rect[] regions)
        {
            Name = name;
            Path = parent + "/" + name;
            offset = worldAnchor - nativeAnchor;
            this.regions = regions;
            var bounds = new Bounds(regions[0].center, regions[0].size);
            foreach (var region in regions)
                bounds.Encapsulate(new Bounds(region.center, region.size));
            Area = bounds;
        }

        internal Vector2 ToWorld(Vector2 native) => native + offset;
        internal Vector2 ToNative(Vector2 world) => world - offset;

        internal bool Contains(Vector2 world)
        {
            foreach (var region in regions)
                if (region.Contains(world)) return true;
            return false;
        }
    }

    internal sealed class MapLayout
    {
        // Anchor the full sprite rectangle, but route markers only around the visible rooms.
        internal static readonly Island Fort = new Island("Bay_Fort", "Bay_Fort",
            new Vector2(35.262018f, 3.840671f), new Vector2(37.72f, -4.15f),
            Rect.MinMaxRect(33.25f, -7.73f, 41.28f, -.62f));

        // The lower dock reaches west under the ship. Keep the ship out of this island's supply.
        internal static readonly Island BlueIsland = new Island("BlueIsland", "Bay_Island",
            new Vector2(34.362009f, -.095213f), new Vector2(36.75f, 8.20f),
            Rect.MinMaxRect(33.25f, 8.45f, 40.66f, 12.06f),
            Rect.MinMaxRect(35.60f, 5.83f, 37.83f, 8.93f),
            Rect.MinMaxRect(31.65f, 4.24f, 37.83f, 6.32f));

        // The west passage runs between mainland rooms. Only the entrance reaches the fort's latitude.
        internal static readonly Island KelpForest = new Island("Kelp_Forest", "Kelp_Forest",
            new Vector2(35.878015f, -2.296999f), new Vector2(32.42f, -11.12f),
            Rect.MinMaxRect(28.22f, -11.47f, 31.35f, -7.50f),
            Rect.MinMaxRect(23.54f, -11.62f, 30.80f, -10.65f),
            Rect.MinMaxRect(30.10f, -11.34f, 34.41f, -8.88f),
            Rect.MinMaxRect(34.06f, -10.40f, 41.30f, -8.50f),
            Rect.MinMaxRect(34.98f, -12.32f, 37.49f, -10.94f),
            Rect.MinMaxRect(32.14f, -14.70f, 35.35f, -10.45f));

        private static readonly Island Pillars = new Island("Undersea", "Bay_Island_Pillars",
            new Vector2(33.610009f, 1.870001f), new Vector2(30.61f, 5.86f),
            Rect.MinMaxRect(27.94f, 4.23f, 31.51f, 7.49f));

        private static readonly Island Tavern = new Island("Undersea", "Bay_Island_Tavern",
            new Vector2(33.047010f, 1.747001f), new Vector2(29.43f, 1.747001f),
            Rect.MinMaxRect(27.88f, .26f, 30.50f, 2.37f));

        private static readonly Island Clam = new Island("Undersea", "Bay_Island_Clam",
            new Vector2(32.580010f, 2.445045f), new Vector2(32.03f, 2.445045f),
            Rect.MinMaxRect(30.58f, .26f, 35.52f, 4.00f));

        private static readonly Island Twins = new Island("Undersea", "Bay_Island_Twins",
            new Vector2(34.860010f, 1.681999f), new Vector2(32.12f, -2.36f),
            Rect.MinMaxRect(28.80f, -3.80f, 33.03f, -1.46f));

        private static readonly Island Reef = new Island("Undersea", "Bay_Island_Test",
            new Vector2(36.487610f, 1.538996f), new Vector2(28.54f, -5.58f),
            Rect.MinMaxRect(23.66f, -6.87f, 33.04f, -5.41f));

        private static readonly Island Mansion = new Island("Undersea", "Bay_Mansion",
            new Vector2(31.944010f, 1.538725f), new Vector2(36.50f, 1.538725f),
            Rect.MinMaxRect(35.62f, -.52f, 41.00f, 3.22f));

        internal readonly IReadOnlyList<Island> Islands;
        internal readonly Island? Focus;
        internal readonly bool HideCompass;

        private MapLayout(List<Island> islands, string? origin)
        {
            Islands = islands;
            if (origin == null) return;
            Focus = islands.Find(island => island.Name == origin);
            HideCompass = Focus == null;
            if (HideCompass && islands.Count > 0) Focus = islands[0];
        }

        internal static MapLayout? Select(PlayerData data, bool restricted, string? origin)
        {
            // The ship has its own temporary map, even when other islands are unlocked.
            if (restricted || origin == "Galleon") return null;
            var islands = new List<Island>();
            if (data.HasBayFortMap || data.mapAllRooms) islands.Add(Fort);
            if (data.HasBlueIslandMap || data.mapAllRooms) islands.Add(BlueIsland);
            if (data.HasBayKelpForestMap || data.mapAllRooms) islands.Add(KelpForest);
            if (data.HasBaySeaMap || data.mapAllRooms)
            {
                AddVisited(Pillars, data.visitedBayPillar);
                AddVisited(Tavern, data.visitedBayTavern);
                AddVisited(Clam, data.visitedBayClam);
                AddVisited(Twins, data.visitedBayTwins);
                AddVisited(Reef, data.visitedBayReef);
                AddVisited(Mansion, data.visitedBayMansion);
            }
            if (origin == null && islands.Count == 0) return null;
            return new MapLayout(islands, origin);

            void AddVisited(Island island, bool visited)
            {
                // The tavern flag is set indoors. An exact landing scene also proves a visit.
                if (visited || data.scenesVisited?.Contains(island.Name) == true)
                    islands.Add(island);
            }
        }

        internal Island? At(Vector2 world)
        {
            foreach (var island in Islands)
                if (island.Contains(world)) return island;
            return null;
        }

        // The game pans the map under a fixed cursor, so its bounds are reflected.
        internal Bounds Expand(ref Bounds markers, Bounds viewport, MarkerStore? store = null)
        {
            foreach (var island in Islands)
            {
                var area = new Bounds(viewport.center - (Vector3)island.Center, island.Area.size);
                if (markers.size.x > 0 || markers.size.y > 0) markers.Encapsulate(area);
                else markers = area;
                if (store == null) continue;
                foreach (var color in store[island])
                    foreach (var point in color.List)
                        markers.Encapsulate(viewport.center - (Vector3)island.ToWorld(point));
            }

            var size = markers.size - viewport.size;
            return new Bounds(markers.center, new Vector3(Math.Max(0, size.x), Math.Max(0, size.y)));
        }
    }
}
