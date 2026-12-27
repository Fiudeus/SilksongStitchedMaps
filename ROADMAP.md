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
- [ ] Arrange all Sea of Sorrow islands along their travel routes.
- [ ] Keep island positions fixed regardless of unlock order.
- [ ] Apply map ownership checks to every island.
- [ ] Adjust panning and zoom limits to visible areas.

## Phase 4 — Testing and Release

- [ ] Test new, partial, and completed saves.
- [ ] Verify keyboard and controller navigation.
- [ ] Place and remove a fort marker while in Pharloom and verify the removal after reloading.
- [x] Check that the native maps display mainland and fort markers with the plugin disabled.
- [x] Confirm that both test markers keep their positions on the fort map after re-enabling the plugin.
- [ ] Verify that game progress stays intact with the plugin disabled and re-enabled.
- [ ] Prepare installation instructions and in-game screenshots.
- [ ] Package and release the mod.
