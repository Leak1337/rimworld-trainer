# RimWorld Trainer roadmap

## Current state · 3 December 2026

- The [latest public release](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.5) is **1.0.5**. It includes the live dashboard, basic cheats, the colonist editor and colony tools.
- The source is **1.0.7**. Combat & defense from 1.0.6 and World & events from 1.0.7 landed together in [2f2e3e4](https://github.com/Leak1337/rimworld-trainer/commit/2f2e3e4c2a7502ad25081b3b69a302b2e31e96bc).
- The Release build passed with zero warnings and errors. `artifacts/RimWorldTrainer-1.0.7.zip` contains the 1.0.7 manifest, trainer and Harmony assemblies, Harmony license and temperature definition.
- The local UI build is installed in the shortcut's test game. Its separate package is `artifacts/RimWorldTrainer-1.0.7-ui.zip`.

## Headless test results · 3 December 2026

All runs used **RimWorld 1.7.5021 rev1365** on Windows, the versioned trainer ZIPs and disposable save folders in standard save mode.

| Check | Result |
| --- | --- |
| Clean install, base game | 1.0.7 generated a new colony with all DLC disabled. Basic cheats, combat rules and raid blocking started off, speed defaulted to 1×, and the raid and speed hooks were available. |
| Upgrade with all five DLCs | 1.0.5 created a save and a trainer checkpoint from a copy of `Colonist Test`. 1.0.7 loaded both, preserved the tested favorite, dashboard settings, basic cheat rule and colonist profile, and used default values for the new settings. Both original save files stayed byte-identical. |
| Save and reload with all five DLCs | Perfect Aim, raid blocking, 3× speed and a +12 °C map temperature offset survived a 1.0.7 save and reload. All seven combat hooks and both world hooks registered. |
| Combat and world behavior with all five DLCs | Friendly-fire protection blocked allied damage when enabled. The simulation rate tripled at 3× and stayed at zero while paused. The raid switch blocked a non-trainer hostile raid, let a trainer-started raid through, and still blocked non-trainer raids afterward. |
| Local UI build | A headless drawing probe completed 38 passes across 19 views at two window sizes, including search, Dashboard, Combat & defense, World & events and the colonist editor. Interactive clicks and the native graphics renderer remain to be checked. |

The runs exited with code 0 and logged no trainer errors. The fixture load in 1.0.5 logged save-data warnings. RimWorld also logged headless graphics and shutdown warnings.

## 1. Validate 1.0.7 in RimWorld

Run the remaining behavior and DLC checks in disposable colonies. Use `-Headless -QuitAfterBoot` for automated checks and reserve a separate run for controls that require the game UI. Record the game build, mod version, active DLC, save mode, result and relevant log output for each run.

| Area | Acceptance checks |
| --- | --- |
| Install and update | Both the trainer button and configured hotkey open the menu after a clean install and after a 1.0.5 upgrade. Verify that the menu exposes the settings and favorites confirmed by the headless checks. |
| Combat & defense | Exercise the six remaining switches with supported equipment, including shields and ammunition. Confirm that actions affect the intended visible hostiles on the active map. Verify single-target capture, a full prison, cancellation and a change of active map before confirmation. |
| World & events | Verify the raid and speed controls in the panel. Check trader incidents, weather, local time and season, temperature adjustment and reset, fire removal, faction relations, teleport and reveal. |
| Save and reload | Verify scope across two home maps and confirm that the temperature override stays with the map where it was set. Check the checkpoint availability message in Commitment mode. |
| Existing menus and dashboard | Smoke-test the live dashboard, colonist editor, basic cheats, item placement, research and construction. Check search, pinned actions, scrolling, tooltips and layout changes at different UI scales. |
| DLC | Exercise the trainer menu in the base game, with each expansion on its own and with all five enabled. Check Royalty honor and psyfocus, Ideology certainty and fluid development, Biotech bandwidth and gene conflicts, Anomaly project completion and Odyssey fuel and launch readiness. Verify pinned DLC actions reappear when an expansion is re-enabled. |

Fix and retest any failures that prevent loading a save, affect the wrong target or map, break persistence, or cause recurring trainer errors. The release is ready when the clean install, 1.0.5 upgrade and compatibility checks pass on the builds advertised for the release.

## 2. Package and publish 1.0.7

1. Build from the tested commit with the .NET 10 SDK and the target game assemblies. Verify the project and mod manifest versions agree. Inspect the final ZIP for the `RimWorldTrainer/` folder, trainer DLL, Harmony DLL and license, and mod definitions.
2. Repeat the clean install and load a copied save using the final ZIP. Test each additional RimWorld build before listing it as supported. Evaluate RimWorld 1.6 separately if support is needed.
3. Publish the tested ZIP with release notes covering both new panels, the tested game builds and DLC combinations, and update instructions. Update the README download link and verify it resolves to the new release asset.

## 3. Prioritize improvements after release

1. Address issues from the release checks and player reports. Keep search and favorites focused on the exact action and show the reason when a prerequisite is missing.
2. Add reusable item presets for item, material and quantity. Preview the full selection before map placement.
3. Extend the existing dashboard with shortcuts from colony status and project summaries to the relevant controls where the release checks reveal gaps.
4. Scope DLC improvements around Biotech control groups, Anomaly project discovery and specific Odyssey launch blockers.

For each new action, verify its target, search entry, tooltip and unavailable state. Check save and reload for actions that change persistent state.
