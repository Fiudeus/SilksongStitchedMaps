using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal sealed class MarkerStore
    {
        internal const int IslandLimit = 3;
        private const int MainlandLimit = 9;
        private static readonly int Colors = Enum.GetValues(typeof(MapMarkerMenu.MarkerTypes)).Length;
        private readonly PlayerData data;
        private readonly Dictionary<Island, WrappedVector2List[]> buckets =
            new Dictionary<Island, WrappedVector2List[]>();
        internal readonly MapLayout Layout;

        internal MarkerStore(PlayerData data, MapLayout layout)
        {
            this.data = data;
            Layout = layout;
            foreach (var island in layout.Islands)
                buckets.Add(island, Read(data.GetPlacedMarkers(island.Name)));
        }

        internal WrappedVector2List[] this[Island island] => buckets[island];

        private static WrappedVector2List[] Read(WrappedVector2List[]? saved)
        {
            if (saved != null && saved.Length >= Colors && Array.IndexOf(saved, null) < 0)
                return saved;
            // Keep the original lists and indices. A new bucket stays transient until an edit.
            var bucket = new WrappedVector2List[Math.Max(Colors, saved?.Length ?? 0)];
            if (saved != null)
                Array.Copy(saved, bucket, saved.Length);
            for (int i = 0; i < bucket.Length; i++)
                bucket[i] ??= new WrappedVector2List();
            return bucket;
        }

        internal List<Vector2> List(int type, Island? island, out int spare)
        {
            // GameMap.SetupMapMarkers initializes the mainland pool before the menu opens.
            var bucket = island == null ? data.GetPlacedMarkers(null) : buckets[island];
            var list = bucket[type].List;
            spare = (island == null ? MainlandLimit : IslandLimit) - list.Count;
            return list;
        }

        internal void Add(List<Vector2> destination, Vector2 position)
        {
            foreach (var pair in buckets)
            {
                foreach (var color in pair.Value)
                {
                    if (color.List != destination) continue;
                    destination.Add(pair.Key.ToNative(position));
                    if (data.GetPlacedMarkers(pair.Key.Name) != pair.Value)
                        data.SetPlacedMarkers(pair.Key.Name, pair.Value);
                    return;
                }
            }
            destination.Add(position);
        }
    }
}
