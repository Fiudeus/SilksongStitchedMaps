using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using SilksongStitchedMaps;
using UnityEngine;

var managed = Environment.GetEnvironmentVariable("SilksongManaged")
    ?? throw new InvalidOperationException("Set SilksongManaged before running the tests.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(managed, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
Run();

[MethodImpl(MethodImplOptions.NoInlining)]
static void Run()
{
    // Do not invoke Unity constructors, load saves, or install the plugin.
    var pd = (PlayerData)RuntimeHelpers.GetUninitializedObject(typeof(PlayerData));
    pd.PlacedMarkersIsolatedSceneGroups = new MapMarkersData();
    pd.scenesVisited = new() { "Bay_Island", "Bay_Fort_01" };
    pd.scenesMapped = new() { "Bay_Fort_01" };
    pd.HasBlueIslandMap = true;
    Check(FortLayout.Select(pd, false, false) == DetailedMap.Native, "visits and another map do not unlock the fort");
    Check(FortLayout.Select(pd, false, true) == DetailedMap.Mainland, "another island can open Pharloom without revealing the fort");
    pd.HasBayKelpForestMap = true;
    Check(FortLayout.Select(pd, true, true) == DetailedMap.Native, "island access respects restricted areas");
    pd.HasBayFortMap = true;
    Check(FortLayout.Select(pd, false, true) == DetailedMap.WithFort, "an owned fort appears from another island without revisiting");
    Check(FortLayout.Select(pd, false, false) == DetailedMap.WithFort, "a purchase takes effect from Pharloom");
    pd.HasBlueIslandMap = false;
    pd.HasBayKelpForestMap = false;
    Check(FortLayout.Select(pd, false, true) == DetailedMap.WithFort, "the current island map is not required");
    Check(FortLayout.Select(pd, true, false) == DetailedMap.Native, "restricted map stays restricted");
    pd.HasBayFortMap = false;
    pd.mapAllRooms = true;
    Check(FortLayout.Select(pd, false, false) == DetailedMap.WithFort, "native all-rooms override");
    Check(pd.scenesMapped.SetEquals(new[] { "Bay_Fort_01" }) && pd.scenesVisited.Count == 2, "progress unchanged");

    var center = new Vector2(35.262018f, 3.840671f);
    var displayed = FortLayout.ToWorld(center);
    Check(Near(displayed, new Vector2(37.72f, -4.15f)), "fixed fort anchor");
    for (int i = 0; i < 100; ++i)
        displayed = FortLayout.ToWorld(FortLayout.ToNative(displayed));
    Check(Near(displayed, new Vector2(37.72f, -4.15f)), "no coordinate drift");
    var dock = FortLayout.ToWorld(new Vector2(32.14801f, 0.536f));
    Check(Near(dock, new Vector2(34.60599f, -7.45467f)) && FortLayout.Contains(dock), "submarine dock");
    Check(!FortLayout.Contains(new Vector2(32.87f, -2f)) &&
          !FortLayout.Contains(new Vector2(37f, -.37f)) &&
          !FortLayout.Contains(new Vector2(27f, 1f)), "neighbors and the mainland are outside the fort");

    var scroll = new Bounds(new Vector3(1, 0), new Vector3(10, 8));
    var marker = new Bounds(new Vector3(-1, 0), new Vector3(36, 20));
    var zoom = FortLayout.Expand(ref marker, scroll);
    Check(marker.min.x < -40 && marker.max.x == 17 && marker.max.y == 10, "pan includes both regions");
    Check(Math.Abs(zoom.min.x - marker.min.x - 5) < .001f && zoom.max.x == 12, "viewport offset applied once");
    var empty = default(Bounds);
    var solo = FortLayout.Expand(ref empty, scroll);
    Check(solo.center.x < -35 && solo.size.x == 0, "fort alone does not include the origin");

    var mainland = Enumerable.Range(0, 5).Select(_ => new WrappedVector2List()).ToArray();
    var other = new[] { new WrappedVector2List() };
    pd.SetPlacedMarkers(null, mainland);
    pd.SetPlacedMarkers("Bay_Island", other);
    var markers = new MarkerStore(pd);
    Check(markers.List(0, true, out int spare).Count == 0 && spare == 3, "new island supply");
    Check(pd.GetPlacedMarkers("Bay_Fort") == null, "viewing creates no saved island bucket");
    var land = markers.List(0, false, out spare);
    Check(spare == 9 && land == mainland[0].List, "mainland supply");
    for (int i = 0; i < 9; i++) markers.Add(land, new Vector2(i, i));
    var fort = markers.List(0, true, out _);
    markers.Add(fort, dock);
    markers.Add(fort, displayed);
    markers.Add(fort, displayed + Vector2.one);
    Check(Near(pd.GetPlacedMarkers("Bay_Fort")[0].List[0], new Vector2(32.14801f, .536f)), "stored coordinates are local");
    markers.List(0, false, out spare);
    Check(spare == 0 && Near(land[8], new Vector2(8, 8)), "all nine mainland slots preserved");
    markers.List(0, true, out spare);
    Check(spare == 0 && fort.Count == 3, "independent island limit");
    markers.List(0, true, out _).RemoveAt(1);
    Check(fort.Count == 2 && land.Count == 9 && Near(FortLayout.ToWorld(fort[1]), displayed + Vector2.one),
        "removal by island index leaves the mainland alone");
    pd.PlacedMarkersIsolatedSceneGroups.OnBeforeSerialize();
    pd.PlacedMarkersIsolatedSceneGroups.OnAfterDeserialize();
    var reopened = new MarkerStore(pd);
    Check(Near(FortLayout.ToWorld(reopened.List(0, true, out spare)[0]), dock) && spare == 1, "reopen after serialization");
    Check(reopened.Fort == pd.GetPlacedMarkers("Bay_Fort"), "reuse an existing complete marker bucket");
    var shortBucket = new[] { reopened.Fort[0] };
    pd.SetPlacedMarkers("Bay_Fort", shortBucket);
    var legacy = new MarkerStore(pd);
    Check(pd.GetPlacedMarkers("Bay_Fort") == shortBucket && legacy.List(4, true, out _).Count == 0,
        "viewing an older bucket does not resize it in the save");
    legacy.Add(legacy.List(4, true, out _), displayed);
    Check(pd.GetPlacedMarkers("Bay_Fort")[0] == shortBucket[0] && Near(pd.GetPlacedMarkers("Bay_Fort")[4].List[0], center),
        "adding another color keeps existing marker indices and converts once");
    Check(pd.GetPlacedMarkers("Bay_Island") == other && pd.GetPlacedMarkers(null) == mainland, "unrelated buckets unchanged");
}

static bool Near(Vector2 a, Vector2 b) => Math.Abs(a.x - b.x) < 1e-5f && Math.Abs(a.y - b.y) < 1e-5f;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}
