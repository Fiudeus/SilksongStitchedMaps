using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilksongStitchedMaps
{
    internal sealed class MarkerStore
    {
        internal const int FortLimit = 3;
        private const int MainlandLimit = 9;
        private static readonly int Colors = Enum.GetValues(typeof(MapMarkerMenu.MarkerTypes)).Length;
        private readonly PlayerData data;
        internal readonly WrappedVector2List[] Fort;

        internal MarkerStore(PlayerData data)
        {
            this.data = data;
            var saved = data.GetPlacedMarkers(FortLayout.Name);
            if (saved != null && saved.Length >= Colors && Array.IndexOf(saved, null) < 0)
            {
                Fort = saved;
                return;
            }
            // Keep the original lists and indices. A new bucket stays transient until an edit.
            Fort = new WrappedVector2List[Math.Max(Colors, saved?.Length ?? 0)];
            if (saved != null)
                Array.Copy(saved, Fort, saved.Length);
            for (int i = 0; i < Fort.Length; i++)
                Fort[i] ??= new WrappedVector2List();
        }

        internal List<Vector2> List(int type, bool fort, out int spare)
        {
            // GameMap.SetupMapMarkers initializes the mainland pool before the menu opens.
            var bucket = fort ? Fort : data.GetPlacedMarkers(null);
            var list = bucket[type].List;
            spare = (fort ? FortLimit : MainlandLimit) - list.Count;
            return list;
        }

        internal void Add(List<Vector2> destination, Vector2 position)
        {
            foreach (var color in Fort)
            {
                if (color.List != destination) continue;
                destination.Add(FortLayout.ToNative(position));
                if (data.GetPlacedMarkers(FortLayout.Name) != Fort)
                    data.SetPlacedMarkers(FortLayout.Name, Fort);
                return;
            }
            destination.Add(position);
        }
    }
}
