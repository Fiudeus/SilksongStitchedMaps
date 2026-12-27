using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using GlobalEnums;
using SilksongStitchedMaps;
using UnityEngine;

try
{
    var managed = Environment.GetEnvironmentVariable("SilksongManaged")
        ?? throw new InvalidOperationException("Set SilksongManaged before running the tests.");
    AssemblyLoadContext.Default.Resolving += (context, name) =>
    {
        var file = Path.Combine(managed, name.Name + ".dll");
        return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
    };
    Run();
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    Environment.ExitCode = 1;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Run()
{
    // Do not invoke Unity constructors, load saves, or install the plugin.
    var pd = (PlayerData)RuntimeHelpers.GetUninitializedObject(typeof(PlayerData));
    pd.PlacedMarkersIsolatedSceneGroups = new MapMarkersData();
    pd.scenesVisited = new() { "Bay_Island", "Bay_Fort_01", "Bay_Cave_01" };
    pd.scenesMapped = new() { "Bay_Fort_01" };
    Check(MapLayout.Select(pd, false, null) == null, "visits and ink alone keep the native mainland map");
    var empty = MapLayout.Select(pd, false, "Bay_Fort")!;
    Check(empty.Islands.Count == 0 && empty.HideCompass && empty.Focus == null,
        "an unowned fort can open Pharloom without revealing other islands");
    Check(MapLayout.Select(pd, false, "Galleon") == null, "native galleon view before map pickup");
    pd.HasBayGalleonMap = true;
    Check(MapLayout.Select(pd, false, "Galleon") == null, "native galleon view after map pickup");
    Check(MapLayout.Select(pd, false, null) == null, "the ship map alone leaves Pharloom unchanged");
    pd.HasBayGalleonMap = false;
    var kelp = MapLayout.KelpForest;
    pd.HasBayKelpForestMap = true;
    var kelpOnly = MapLayout.Select(pd, false, "Kelp_Forest")!;
    Check(kelpOnly.Islands.SequenceEqual(new[] { kelp }) && kelpOnly.Focus == kelp && !kelpOnly.HideCompass,
        "the Kelp Forest map alone shows the caves and keeps the compass");
    pd.HasBayKelpForestMap = false;

    var fort = MapLayout.Fort;
    var blue = MapLayout.BlueIsland;
    pd.HasBlueIslandMap = true;
    var blueOnly = MapLayout.Select(pd, false, null)!;
    Check(blueOnly != null && blueOnly.Islands.SequenceEqual(new[] { blue }),
        "the Blue Island map alone opens a combined view from Pharloom");
    Check(blueOnly!.Focus == null && !blueOnly.HideCompass, "native mainland focus and compass");
    Check(blueOnly.At(fort.Center) == null, "a mapped but unowned fort cannot take markers");
    var fromFort = MapLayout.Select(pd, false, "Bay_Fort")!;
    Check(fromFort.Focus == blue && fromFort.HideCompass, "an unowned origin focuses the only owned island");
    pd.HasBayFortMap = true;
    var both = MapLayout.Select(pd, false, "Bay_Island")!;
    Check(both.Islands.Count == 2 && both.At(fort.Center) == fort && both.At(blue.Center) == blue,
        "acquiring the fort adds it without revisiting either island");
    Check(both.Focus == blue && !both.HideCompass, "focus and compass follow Blue Island");
    var inFort = MapLayout.Select(pd, false, "Bay_Fort")!;
    Check(inFort.Focus == fort && !inFort.HideCompass, "focus and compass follow the fort");
    Check(MapLayout.Select(pd, false, "Galleon") == null, "owned islands cannot take focus aboard the ship");
    pd.HasBayGalleonMap = true;
    Check(MapLayout.Select(pd, false, "Galleon") == null, "owned ship map stays native alongside other maps");
    Check(MapLayout.Select(pd, false, null)!.Islands.SequenceEqual(both.Islands) &&
          MapLayout.Select(pd, false, "Bay_Fort")!.Focus == fort,
        "leaving the ship restores the stitched view without adding the ship");
    pd.HasBayGalleonMap = false;
    Check(MapLayout.Select(pd, true, "Bay_Island") == null && MapLayout.Select(pd, true, null) == null,
        "restricted views stay native");

    var locked = MapLayout.Select(pd, false, "Kelp_Forest")!;
    Check(locked.HideCompass && locked.At(kelp.Center) == null, "visiting the caves does not grant their map");
    pd.HasBayKelpForestMap = true;
    var all = MapLayout.Select(pd, false, "Kelp_Forest")!;
    Check(all.Islands.SequenceEqual(new[] { fort, blue, kelp }) && all.Focus == kelp && !all.HideCompass,
        "acquiring Kelp Forest keeps both earlier islands in place and focuses the caves");
    pd.HasBayFortMap = false;
    Check(MapLayout.Select(pd, false, null)!.Islands.SequenceEqual(new[] { blue, kelp }),
        "Blue Island and Kelp Forest do not reveal the fort");
    pd.HasBayFortMap = true;
    pd.HasBlueIslandMap = false;
    Check(MapLayout.Select(pd, false, null)!.Islands.SequenceEqual(new[] { fort, kelp }),
        "the fort and Kelp Forest do not reveal Blue Island");
    pd.HasBayKelpForestMap = false;
    var fortOnly = MapLayout.Select(pd, false, "Bay_Island")!;
    Check(fortOnly.Islands.SequenceEqual(new[] { fort }) && fortOnly.At(blue.Center) == null,
        "the fort can be owned first");
    pd.HasBlueIslandMap = true;
    var reverse = MapLayout.Select(pd, false, null)!;
    Check(reverse.Islands.SequenceEqual(both.Islands) && reverse.Focus == null,
        "island placement is independent of acquisition order");
    pd.HasBlueIslandMap = pd.HasBayFortMap = false;
    pd.mapAllRooms = true;
    Check(MapLayout.Select(pd, false, "Galleon") == null, "the all-rooms override keeps the ship native");
    Check(MapLayout.Select(pd, false, null)!.Islands.SequenceEqual(all.Islands), "native all-rooms override");
    Check(pd.scenesMapped.SetEquals(new[] { "Bay_Fort_01" }) &&
          pd.scenesVisited.SetEquals(new[] { "Bay_Island", "Bay_Fort_01", "Bay_Cave_01" }), "progress unchanged");

    var center = new Vector2(35.262018f, 3.840671f);
    var displayed = fort.ToWorld(center);
    Check(Near(displayed, new Vector2(37.72f, -4.15f)), "fixed fort anchor");
    var blueCenter = new Vector2(34.362009f, -.095213f);
    Check(Near(blue.ToWorld(blueCenter), new Vector2(36.75f, 8.20f)), "fixed Blue Island anchor");
    foreach (var island in all.Islands)
    {
        var point = new Vector2(32.14801f, .536f);
        for (int i = 0; i < 100; ++i) point = island.ToNative(island.ToWorld(point));
        Check(Near(point, new Vector2(32.14801f, .536f)), island.Name + " round trip without drift");
    }
    var dock = fort.ToWorld(new Vector2(32.14801f, .536f));
    Check(Near(dock, new Vector2(34.60599f, -7.45467f)) && both.At(dock) == fort, "fort dock");
    var upper = blue.ToWorld(new Vector2(32.141009f, .554f));
    var lower = blue.ToWorld(new Vector2(29.769009f, -3.745f));
    Check(Near(upper, new Vector2(34.529f, 8.849213f)) && both.At(upper) == blue, "upper Blue Island dock");
    Check(Near(lower, new Vector2(32.157f, 4.550213f)) && both.At(lower) == blue, "lower Blue Island dock");
    Check(both.At(new Vector2(32.87f, -2f)) == null && both.At(new Vector2(37f, -.37f)) == null &&
          both.At(new Vector2(27f, 1f)) == null, "neighbors and the mainland are outside the fort");
    Check(both.At(new Vector2(32.5f, 10f)) == null && both.At(new Vector2(31.3f, 5f)) == null &&
          both.At(new Vector2(34f, 3.8f)) == null, "Blue Island leaves room for the ship, pillars and clam");

    var scroll = new Bounds(new Vector3(1, 0), new Vector3(10, 8));
    var pan = new PanLimits(both, new Bounds(new Vector3(-1, 0), new Vector3(36, 20)), scroll);
    var marker = pan.Markers;
    var zoom = pan.Zoomed;
    Check(marker.min.x < -40 && marker.max.x == 17 && marker.max.y == 10 && marker.min.y < -11.9f,
        "pan includes both islands and the mainland");
    Check(Math.Abs(zoom.min.x - marker.min.x - 5) < .001f && zoom.max.x == 12, "viewport offset applied once");
    var solo = new PanLimits(fortOnly, default, scroll);
    Check(solo.Zoomed.center.x < -35 && solo.Zoomed.size.x == 0 && solo.Markers.min.y > 0,
        "fort alone excludes the other island and origin");
    var north = new PanLimits(blueOnly, default, scroll).Markers;
    Check(north.max.y < -4 && north.min.y < -11.9f, "Blue Island alone excludes the fort");

    CheckCamera(blueOnly, kelpOnly, all);
    CheckOverview(empty, fortOnly, both, inFort);
    CheckSeaIslands();
    CheckKelpForest(kelpOnly, all);
    CheckMarkers(pd, all, fortOnly, dock, displayed, upper, lower);
}

static void CheckCamera(MapLayout blueOnly, MapLayout kelpOnly, MapLayout all)
{
    // The full mainland reaches below the islands. A purely rectangular limit
    // lets the camera scroll just as far east at the Abyss as at Blue Island.
    var window = new Bounds(new Vector3(0, .76f), new Vector3(18, 7));
    var mainland = new Bounds(new Vector3(-2, .76f), new Vector3(52, 40));
    var blue = new PanLimits(blueOnly, mainland, window);
    var kelp = new PanLimits(kelpOnly, mainland, window);
    var full = new PanLimits(all, mainland, window);
    foreach (bool placing in new[] { false, true })
    {
        float scale = placing ? 1.4f : 1.15f;
        float half = placing ? 9f / scale : 9f;
        float East(PanLimits limits, float mapY) =>
            half - limits.EastAt((.76f - mapY) * scale, Vector2.one * scale, placing) / scale;

        Check(Math.Abs(East(blue, -11) - 28) < .001f,
            "Blue Island does not extend the eastern limit at the depth of Kelp Forest");
        Check(Math.Abs(East(kelp, 8) - 28) < .001f,
            "Kelp Forest does not extend the eastern limit at the height of Blue Island");
        Check(Math.Abs(East(blue, 8) - 40.66f) < .001f && Math.Abs(East(kelp, -11) - 41.3f) < .001f,
            "both single-island layouts still reach their eastern rooms");
        Check(East(full, 8) > 41.29f && East(full, 0) > 41.29f && East(full, -11) > 41.29f,
            "panning between two unlocked islands keeps the eastern edge reachable");
        Check(East(blue, 1) > 28 && East(blue, 1) < 40.66f && Math.Abs(East(blue, 2) - East(blue, 1) - 1) < .001f,
            "the eastern limit returns gradually to the mainland");
    }
}

static void CheckOverview(MapLayout empty, MapLayout fortOnly, MapLayout both, MapLayout inFort)
{
    Check(OverviewLayout.Zoom(empty, MapZone.UNDERSEA) == null, "no sea target without a visible island");
    Check(OverviewLayout.Zoom(inFort, MapZone.PHARLOOM_BAY) == null &&
          OverviewLayout.Zoom(inFort, MapZone.CLOVER) == null,
        "an explicit mainland selection wins over the current island");
    var fortTarget = -MapLayout.Fort.Center * 1.15f;
    Check(Near(OverviewLayout.Zoom(fortOnly, MapZone.UNDERSEA)!.Value, fortTarget),
        "one visible island centers the sea on that island");
    Check(Near(OverviewLayout.Zoom(inFort, MapZone.BAY_FORT)!.Value, fortTarget) &&
          Near(OverviewLayout.Zoom(inFort, MapZone.UNDERSEA)!.Value, fortTarget) &&
          Near(OverviewLayout.Zoom(both, MapZone.UNDERSEA)!.Value, -MapLayout.BlueIsland.Center * 1.15f),
        "selecting the sea from an island returns to that island");

    var data = (PlayerData)RuntimeHelpers.GetUninitializedObject(typeof(PlayerData));
    data.HasBayFortMap = data.HasBlueIslandMap = true;
    var fromLand = MapLayout.Select(data, false, null)!;
    var combined = MapLayout.Fort.Area;
    combined.Encapsulate(MapLayout.BlueIsland.Area);
    Check(Near(OverviewLayout.Zoom(fromLand, MapZone.UNDERSEA)!.Value, -(Vector2)combined.center * 1.15f),
        "from Pharloom the sea centers on the visible island bounds");
    data.HasBayKelpForestMap = true;
    var caves = MapLayout.Select(data, false, "Kelp_Forest")!;
    Check(Near(OverviewLayout.Zoom(caves, MapZone.KELP_FOREST)!.Value, -MapLayout.KelpForest.Center * 1.15f),
        "sea selection includes Kelp Forest's own zone");
    Check(OverviewLayout.IsSea(MapZone.CORAL_CAVERNS) && !OverviewLayout.IsSea(MapZone.PHARLOOM_BAY),
        "sea zones match the game's wide map mask");
    Check(OverviewLayout.OverSea(caves, MapLayout.KelpForest.Center) &&
          OverviewLayout.OverSea(caves, MapLayout.Fort.Center) &&
          !OverviewLayout.OverSea(fromLand, MapLayout.KelpForest.Center) &&
          !OverviewLayout.OverSea(caves, new Vector2(18, 3)),
        "zooming out follows the panned location and ignores hidden islands");
}

static void CheckIslandCombinations(PlayerData pd, (string Name, Action<bool> Visit, Vector2 Dock, Vector2 World)[] sea)
{
    // One bit per location. The first three bits are independent maps, the rest are visits.
    var islands = new (string Name, Action<bool> Enable, Vector2 Dock, Vector2 World)[]
    {
        ("Bay_Fort", v => pd.HasBayFortMap = v, new(32.14801f, .536f), new(34.60599f, -7.45467f)),
        ("Bay_Island", v => pd.HasBlueIslandMap = v, new(32.141009f, .554f), new(34.529f, 8.849213f)),
        ("Kelp_Forest", v => pd.HasBayKelpForestMap = v, new(32.149015f, .534f), new(28.691f, -8.289f))
    }.Concat(sea.Select(s => (s.Name, Enable: s.Visit, s.Dock, s.World))).ToArray();
    var docks = islands.Select(s => (s.Name, s.World))
        .Append((Name: "Bay_Island", World: new Vector2(32.157f, 4.550213f))).ToArray();

    for (int mask = 0; mask < 1 << islands.Length; mask++)
    {
        var owned = new HashSet<string>();
        var visible = new HashSet<string>();
        for (int i = 0; i < islands.Length; i++)
        {
            bool enabled = (mask & (1 << i)) != 0;
            islands[i].Enable(enabled);
            if (!enabled) continue;
            visible.Add(islands[i].Name);
            if (i < 3) owned.Add(islands[i].Name);
        }

        pd.HasBaySeaMap = false;
        Verify(MapLayout.Select(pd, false, null), owned, "before sea map pickup");
        pd.HasBaySeaMap = true;
        var land = MapLayout.Select(pd, false, null);
        Verify(land, visible, "after sea map pickup");

        foreach (var (name, _, dock, world) in islands)
        {
            bool shown = visible.Contains(name);
            var island = land?.At(world);
            var fromIsland = MapLayout.Select(pd, false, name);
            Verify(fromIsland, visible, name);
            if (fromIsland == null || fromIsland.HideCompass == shown ||
                island?.Name != (shown ? name : null))
                throw new InvalidOperationException($"Mask {mask}: incorrect dock or compass for {name}");
            if (!shown) continue;
            if (island == null || !Near(island.ToWorld(dock), world) || !Near(island.ToNative(world), dock) ||
                fromIsland.Focus?.Name != name || !Near(fromIsland.Focus.ToWorld(dock), world) ||
                OverviewLayout.Zoom(fromIsland, MapZone.UNDERSEA) is not Vector2 zoom ||
                !Near(zoom, -island.Center * 1.15f))
                throw new InvalidOperationException($"Mask {mask}: incorrect placement or zoom for {name}");
        }
        var layout = land ?? MapLayout.Select(pd, false, "Bay_Fort")!;
        CheckPanForMask(mask, layout, docks.Where(d => visible.Contains(d.Name)));
        Check(visible.Count == 0 ? land == null : land != null && land.Focus == null && !land.HideCompass,
            $"island combination {mask}: ownership, fixed docks, compass, zoom and pan limits");

        void Verify(MapLayout? layout, HashSet<string> expected, string context)
        {
            if (layout == null ? expected.Count != 0 :
                layout.Islands.Count != expected.Count || !expected.SetEquals(layout.Islands.Select(i => i.Name)))
                throw new InvalidOperationException($"Mask {mask}: wrong islands {context}");
        }
    }
}

static void CheckPanForMask(int mask, MapLayout layout, IEnumerable<(string Name, Vector2 World)> docks)
{
    // A wide, tall mainland exposes both empty corners east of its coast.
    var coast = new Bounds(new Vector3(-2, .76f), new Vector3(52, 40));
    var window = new Bounds(new Vector3(0, .76f), new Vector3(18, 7));
    var pan = new PanLimits(layout, coast, window);
    foreach (bool placing in new[] { false, true })
    {
        float scale = placing ? 1.4f : 1.15f;
        float margin = placing ? 9f : 9f * scale;
        float Edge(float y) => (margin - pan.EastAt((.76f - y) * scale, Vector2.one * scale, placing)) / scale;
        float last = Edge(-16);
        for (int y = -15; y <= 16; y++)
        {
            float edge = Edge(y);
            if (edge < 27.999f || edge > 41.301f || Math.Abs(edge - last) > 1.001f)
                throw new InvalidOperationException($"Mask {mask}: coast cut off or abrupt pan at height {y}");
            last = edge;
        }
        foreach (var (name, world) in docks)
            if (Edge(world.y) < world.x)
                throw new InvalidOperationException($"Mask {mask}: cannot reach dock at {name}");
    }
}

static void CheckSeaIslands()
{
    var pd = (PlayerData)RuntimeHelpers.GetUninitializedObject(typeof(PlayerData));
    pd.PlacedMarkersIsolatedSceneGroups = new MapMarkersData();
    var sea = new (string Name, Action<bool> Visit, Vector2 Dock, Vector2 World)[]
    {
        ("Bay_Island_Pillars", v => pd.visitedBayPillar = v, new(32.144009f, .554001f), new(29.144f, 4.544f)),
        ("Bay_Island_Tavern", v => pd.visitedBayTavern = v, new(32.149010f, .555001f), new(28.532f, .555001f)),
        ("Bay_Island_Clam", v => pd.visitedBayClam = v, new(32.140010f, .554999f), new(31.59f, .554999f)),
        ("Bay_Island_Twins", v => pd.visitedBayTwins = v, new(32.138010f, .579999f), new(29.398f, -3.462f)),
        ("Bay_Island_Test", v => pd.visitedBayReef = v, new(32.144010f, .567996f), new(24.1964f, -6.551f)),
        ("Bay_Mansion", v => pd.visitedBayMansion = v, new(32.149010f, .549001f), new(36.705f, .549001f))
    };
    pd.HasBaySeaMap = true;
    pd.DiscoveredLocation_Reef = pd.DiscoveredLocation_Mansion = pd.DiscoveredLocation_Pillars = true;
    pd.scenesMapped = new(sea.Select(s => s.Name));
    pd.scenesVisited = new(sea.Select(s => s.Name + "_sub")) { "Bay_Island" };
    Check(MapLayout.Select(pd, false, null) == null, "sea map, routes, docks and ink do not reveal islands");
    var hidden = MapLayout.Select(pd, false, "Bay_Mansion")!;
    Check(hidden.Islands.Count == 0 && hidden.Focus == null && hidden.HideCompass,
        "an isolated map origin alone does not count as a visit");

    CheckIslandCombinations(pd, sea);
    pd.HasBaySeaMap = true;
    foreach (var s in sea) s.Visit(true);
    pd.HasBayFortMap = pd.HasBlueIslandMap = pd.HasBayKelpForestMap = true;
    var all = MapLayout.Select(pd, false, null)!;
    Check(all.Islands.Count == 9 && MapLayout.Select(pd, true, "Bay_Island_Test") == null,
        "all nine islands coexist and restricted views stay native");
    foreach (var island in all.Islands)
    {
        var local = OverviewLayout.Icon(island) - OverviewLayout.SeaPosition;
        Check(Math.Abs(local.y) >= .55f,
            island.Name + " overview icon stays clear of the centered sea label");
        var fromIsland = MapLayout.Select(pd, false, island.Name)!;
        Check(Near(OverviewLayout.Zoom(fromIsland, MapZone.UNDERSEA)!.Value, -island.Center * 1.15f),
            island.Name + " is the zoom target when selecting the sea from this island");
    }
    Check(OverviewLayout.Icon(MapLayout.BlueIsland).y > OverviewLayout.SeaPosition.y &&
          OverviewLayout.Icon(MapLayout.Fort).y < OverviewLayout.SeaPosition.y &&
          OverviewLayout.Icon(MapLayout.KelpForest).y < OverviewLayout.Icon(MapLayout.Fort).y,
        "the overview keeps Blue Island above the title and Kelp Forest below the fort");
    Check(all.At(new Vector2(30.54f, 1f)) == null && all.At(new Vector2(37f, -.57f)) == null,
        "gaps between the tavern and clam and between the mansion and fort stay clear");
    var store = new MarkerStore(pd, all);
    foreach (var s in sea)
    {
        var island = all.At(s.World)!;
        var local = MapLayout.Select(pd, false, s.Name)!;
        Check(island?.Path == "Undersea/" + s.Name && Near(island.ToWorld(s.Dock), s.World) &&
              local.Focus == island && !local.HideCompass, s.Name + " dock, focus and compass");
        var markers = store.List(0, island, out int spare);
        Check(spare == 3 && pd.GetPlacedMarkers(s.Name) == null, s.Name + " independent marker supply");
        store.Add(markers, s.World);
        Check(Near(pd.GetPlacedMarkers(s.Name)[0].List.Single(), s.Dock), s.Name + " native marker storage");
        s.Visit(false);
    }

    pd.HasBayFortMap = pd.HasBlueIslandMap = pd.HasBayKelpForestMap = false;
    Check(MapLayout.Select(pd, false, null) == null, "saved markers do not reveal unvisited islands");
    foreach (var s in sea)
    {
        pd.scenesVisited.Add(s.Name);
        var single = MapLayout.Select(pd, false, null)!;
        var island = single.Islands.Single();
        var reopened = new MarkerStore(pd, single);
        var bounds = new PanLimits(single, default, default, reopened).Markers;
        Check(single.At(s.World) == island && island == all.At(s.World) &&
              Near(-bounds.center, island.Center) && Near(bounds.size, island.Area.size) &&
              Near(reopened.List(0, island, out int spare).Single(), s.Dock) && spare == 2,
            s.Name + " landing alone restores the same placement, bounds and marker");
        pd.scenesVisited.Remove(s.Name);
    }
}

static void CheckKelpForest(MapLayout kelpOnly, MapLayout all)
{
    var kelp = MapLayout.KelpForest;
    Check(kelp.Path == "Kelp_Forest/Kelp_Forest" &&
          Near(kelp.ToWorld(new Vector2(35.878015f, -2.296999f)), new Vector2(32.42f, -11.12f)),
        "fixed Kelp Forest group and anchor");
    var dock = kelp.ToWorld(new Vector2(32.149015f, .534f));
    Check(Near(dock, new Vector2(28.691f, -8.289f)) && all.At(dock) == kelp, "Kelp Forest dock");
    Check(all.At(new Vector2(23.70f, -11.20f)) == kelp && all.At(new Vector2(41.14f, -8.80f)) == kelp &&
          all.At(new Vector2(33f, -14.53f)) == kelp && all.At(kelp.Center) == kelp,
        "both ends and the deepest room accept cave markers");
    Check(all.At(new Vector2(23.5f, -9f)) == null && all.At(new Vector2(24.5f, -13f)) == null &&
          all.At(new Vector2(30f, -6.7f)) == null && all.At(new Vector2(33f, -16.7f)) == null,
        "Kelp Forest leaves the mainland, reef and Abyss clear");
    var fortEdge = new Vector2(34.6f, -7.55f);
    Check(kelpOnly.At(fortEdge) == null && all.At(fortEdge) == MapLayout.Fort &&
          all.At(new Vector2(34.6f, -8.1f)) == null, "the caves leave the fort and the gap below it clear");
    var bounds = new PanLimits(kelpOnly, default, default).Markers;
    Check(bounds.min.x < -41.14f && bounds.max.x > -23.7f && bounds.min.y > 7 && bounds.max.y > 14.54f,
        "Kelp Forest alone can pan to the outermost rooms");
    bounds = new PanLimits(all, default, default).Markers;
    Check(bounds.min.y < -11.90f && bounds.max.y > 14.54f, "pan reaches from Blue Island to the deepest room");
}

static void CheckMarkers(PlayerData pd, MapLayout all, MapLayout fortOnly, Vector2 dock, Vector2 displayed,
    Vector2 upper, Vector2 lower)
{
    var fort = MapLayout.Fort;
    var blue = MapLayout.BlueIsland;
    var kelp = MapLayout.KelpForest;
    var mainland = Enumerable.Range(0, 5).Select(_ => new WrappedVector2List()).ToArray();
    pd.SetPlacedMarkers(null, mainland);
    var markers = new MarkerStore(pd, all);
    var redFort = markers.List(0, fort, out int spare);
    Check(redFort.Count == 0 && spare == 3, "new island supply");
    var redBlue = markers.List(0, blue, out spare);
    Check(redBlue.Count == 0 && spare == 3 && redBlue != redFort, "separate same-color supplies");
    var redKelp = markers.List(0, kelp, out spare);
    Check(spare == 3 && redKelp != redBlue && redKelp != redFort, "Kelp Forest has its own marker supply");
    Check(pd.GetPlacedMarkers("Bay_Fort") == null && pd.GetPlacedMarkers("Bay_Island") == null &&
          pd.GetPlacedMarkers("Kelp_Forest") == null,
        "viewing creates no saved island buckets");
    var land = markers.List(0, null, out spare);
    Check(spare == 9 && land == mainland[0].List, "mainland supply");
    for (int i = 0; i < 9; i++) markers.Add(land, new Vector2(i, i));
    markers.Add(redFort, dock);
    Check(pd.GetPlacedMarkers("Bay_Island") == null, "editing the fort does not save an empty Blue Island list");
    markers.Add(redFort, displayed);
    markers.Add(redFort, displayed + Vector2.one);
    markers.Add(redBlue, upper);
    markers.Add(redBlue, lower);
    var kelpDock = new Vector2(28.691f, -8.289f);
    markers.Add(redKelp, kelpDock);
    Check(Near(pd.GetPlacedMarkers("Kelp_Forest")[0].List[0], new Vector2(32.149015f, .534f)),
        "Kelp Forest saves the dock in native coordinates");
    Check(Near(pd.GetPlacedMarkers("Bay_Fort")[0].List[0], new Vector2(32.14801f, .536f)), "fort storage is local");
    Check(Near(pd.GetPlacedMarkers("Bay_Island")[0].List[1], new Vector2(29.769009f, -3.745f)),
        "Blue Island storage uses its own inverse translation");
    markers.List(0, null, out spare);
    Check(spare == 0 && Near(land[8], new Vector2(8, 8)), "all nine mainland slots preserved");
    markers.List(0, fort, out spare);
    Check(spare == 0 && redFort.Count == 3, "independent fort limit");
    markers.List(0, blue, out spare);
    Check(spare == 1, "Blue Island keeps its last marker");
    redFort.RemoveAt(1);
    Check(redFort.Count == 2 && land.Count == 9 && Near(fort.ToWorld(redFort[1]), displayed + Vector2.one) &&
          Near(blue.ToWorld(redBlue[1]), lower), "removing an island marker preserves matching indices elsewhere");
    pd.PlacedMarkersIsolatedSceneGroups.OnBeforeSerialize();
    pd.PlacedMarkersIsolatedSceneGroups.OnAfterDeserialize();
    var reopened = new MarkerStore(pd, all);
    Check(Near(kelp.ToWorld(reopened.List(0, kelp, out spare).Single()), kelpDock) && spare == 2,
        "the cave marker survives removing a fort marker and reopening the map");
    Check(Near(fort.ToWorld(reopened.List(0, fort, out spare)[0]), dock) && spare == 1, "reopen fort markers");
    Check(Near(blue.ToWorld(reopened.List(0, blue, out spare)[0]), upper) && spare == 1, "reopen Blue Island markers");
    Check(reopened[fort] == pd.GetPlacedMarkers("Bay_Fort") && reopened[blue] == pd.GetPlacedMarkers("Bay_Island"),
        "reuse existing complete marker buckets");
    var shortBucket = new[] { reopened[fort][0] };
    pd.SetPlacedMarkers("Bay_Fort", shortBucket);
    var legacy = new MarkerStore(pd, all);
    Check(pd.GetPlacedMarkers("Bay_Fort") == shortBucket && legacy.List(4, fort, out _).Count == 0,
        "viewing an older bucket does not resize it in the save");
    legacy.Add(legacy.List(4, fort, out _), displayed);
    Check(pd.GetPlacedMarkers("Bay_Fort")[0] == shortBucket[0] &&
          Near(pd.GetPlacedMarkers("Bay_Fort")[4].List[0], new Vector2(35.262018f, 3.840671f)),
        "adding another color keeps existing marker indices and converts once");
    Check(pd.GetPlacedMarkers("Bay_Island") == reopened[blue] && pd.GetPlacedMarkers(null) == mainland, "unrelated buckets unchanged");
    legacy.Add(legacy.List(1, blue, out _), new Vector2(48, 16));
    var visible = new PanLimits(all, default, default, legacy).Markers;
    Check(visible.min.x <= -48 && visible.min.y <= -16, "pan includes an outlying saved marker");
    var hidden = new PanLimits(fortOnly, default, default, new MarkerStore(pd, fortOnly)).Markers;
    Check(hidden.min.x > -42 && hidden.min.y > 0, "hidden island markers do not expand bounds");
}

static bool Near(Vector2 a, Vector2 b) => Math.Abs(a.x - b.x) < 1e-5f && Math.Abs(a.y - b.y) < 1e-5f;

static void Check(bool success, string name)
{
    if (!success) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}
