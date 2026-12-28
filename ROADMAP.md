# SilksongStitchedMaps Roadmap

## Phase 1 — Setup and Research

- [x] Set up BepInEx and HarmonyX.
- [x] Identify how the game tracks map ownership and room discovery.
- [x] Trace world map, quick map, and marker coordinates.

## Phase 2 — Single-Island Prototype

- [x] Build the fort prototype and test map ownership, coordinates and marker storage offline.
- [x] Open the detailed map from Kelp Forest and see the owned fort alongside Pharloom in-game.
- [x] Check that the Kelp Forest quick map keeps its usual appearance.
- [x] Verify separate mainland and fort marker counts and reload with both sets in place.
- [x] Check the compass in the fort and verify that bench pins and markers align when panning.
- [x] Confirm in-game that the fort is hidden on the detailed map until its map is picked up.
- [x] Verify that resting at a bench adds the visited fort shaft to both the quick and detailed maps.

## Phase 3 — Full Archipelago

- [x] Display two owned islands alongside Pharloom in-game and confirm the existing fort markers stay in place.
- [x] Verify that placing a red marker on the second island leaves the fort's red marker count unchanged.
- [x] Check that the compass follows room changes and the quick map stays local after panning to the fort.
- [x] With two visited islands, verify that the fort stays hidden until map pickup, then appears with its markers while the other island stays in place.
- [x] Verify in-game with simulated visit histories that the shared sea map shows only visited islands.
- [x] Show unlocked mainland regions and the Lower Sea together at maximum zoom-out and zoom into the selected region.
- [x] Arrange the nine permanent island groups along their travel routes and check all ten docks.
- [x] Verify fixed island positions across all 512 visibility combinations.
- [x] Check map ownership for every island, including the visit requirements for the shared sea map.
- [x] Limit eastern panning to visible islands at both detail and marker zoom levels.

## Phase 4 — Testing and Release

- [x] Verify that the Lower Sea stays hidden and panning stops at the mainland with only the Marrow map.
- [x] Verify overview navigation on a completed save and on a partial save without the Pharloom Bay map.
- [x] Verify keyboard navigation in-game and test map panning with simulated stick input.
- [x] Place and remove a fort marker while in Pharloom and verify the removal after reloading.
- [x] Check that the native maps display mainland and fort markers with the plugin disabled.
- [x] Confirm that both test markers keep their positions on the fort map after re-enabling the plugin.
- [x] Verify that game progress stays intact with the plugin disabled and re-enabled.
- [x] Add installation instructions and in-game screenshots to the README.
- [x] Publish [v0.1.0](https://github.com/Fiudeus/SilksongStitchedMaps/releases/tag/v0.1.0) with the plugin DLL.
