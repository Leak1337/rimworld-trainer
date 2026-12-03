# RimWorld Trainer roadmap

## Current state · 3 December 2026

- The [latest public release](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.5) is **1.0.5**. It includes the live dashboard, basic cheats, the colonist editor and colony tools.
- The source is **1.0.7**. Combat & defense from 1.0.6 and World & events from 1.0.7 landed together in [2f2e3e4](https://github.com/Leak1337/rimworld-trainer/commit/2f2e3e4c2a7502ad25081b3b69a302b2e31e96bc).
- The Release build passed with zero warnings and errors. `artifacts/RimWorldTrainer-1.0.7.zip` contains the 1.0.7 manifest, trainer and Harmony assemblies, Harmony license and temperature definition.
- The local UI build is installed in the shortcut's test game. Its separate package is `artifacts/RimWorldTrainer-1.0.7-ui.zip`.
- The latest release candidate is `artifacts/RimWorldTrainer-1.0.7-rc2.zip`. It includes the themed confirmations, the source attribution in `NOTICE`, the project `LICENSE` and Harmony's separate license.

## Headless test results · 3 December 2026

All runs used **RimWorld 1.7.5021 rev1365** on Windows and disposable save folders. The checkpoint guard was also checked in Commitment mode.

| Check | Result |
| --- | --- |
| Clean install, base game | 1.0.7 generated a new colony with all DLC disabled. Basic cheats, combat rules and raid blocking started off, speed defaulted to 1×, and the raid and speed hooks were available. |
| Upgrade with all five DLCs | 1.0.5 created a save and a trainer checkpoint from a copy of `Colonist Test`. 1.0.7 loaded both, preserved the tested favorite, dashboard settings, basic cheat rule and colonist profile, and used default values for the new settings. Both original save files stayed byte-identical. |
| Save and reload with all five DLCs | Perfect Aim, raid blocking, 3× speed and a +12 °C map temperature offset survived a 1.0.7 save and reload. All seven combat hooks and both world hooks registered. |
| Combat and world behavior with all five DLCs | Friendly-fire protection blocked allied damage when enabled. The simulation rate tripled at 3× and stayed at zero while paused. The raid switch blocked a non-trainer hostile raid, let a trainer-started raid through, and still blocked non-trainer raids afterward. |
| Local UI build | A headless drawing probe completed 38 passes across 19 views at two window sizes, including search, Dashboard, Combat & defense, World & events and the colonist editor. Interactive clicks and the native graphics renderer remain to be checked. |
| Single-expansion compatibility | Royalty, Ideology, Biotech, Anomaly and Odyssey each reached play on their own. Each run exposed only its active expansion's trainer panel and saved favorite. Biotech added and removed a supported xenogene, rejected a duplicate, and preserved inherited genes. |
| Royalty and Anomaly behavior | The five-honor grant matched RimWorld's native operation, including the honor spent on an automatic title. The trainer rejected a stale honor preview and refused to complete an Anomaly project with unmet requirements. |
| Calendar, map scope and saves | The calendar advanced to a requested local hour and a season that occurs on the map. A +12 °C offset and a −6 °C offset stayed on their respective home maps through save and reload. Resetting one left the other intact. The checkpoint action was available in standard mode and returned the Commitment-mode restriction when that mode was active. |
| Release candidate ZIPs | A clean extraction of RC1 entered play from a copied `Colonist Test` save with all five DLCs enabled and passed the Royalty-only honor check. RC2 loaded a copy of the interactive test checkpoint. A headless probe verified its short and long dialog draw paths, cancellation without side effects, confirmation exactly once, and the destructive-action flag. Both source saves were preserved. |

The runs exited with code 0 and logged no trainer errors. The fixture load in 1.0.5 logged save-data warnings. RimWorld also logged headless graphics and shutdown warnings.

## In-game test results · 3 December 2026

- On the Windows RimWorld 1.7.5021 rev1365 test install with all five DLCs, RC1 opened from the Trainer button and from a temporarily rebound secondary key. Search accepted physical key events and Enter navigated to the matching action's prerequisite. The default Pause key did not trigger through automation. The original binding was restored.
- The friendly-fire switch, automatic raid block, speed picker and temperature field accepted changes through the visible UI. Each was returned to its original state. Royalty showed the corrected honor preview and kept psyfocus refill unavailable for a pawn without a psylink.
- A trainer checkpoint appeared in the native Load game list and successfully restored the test colony. The game was left paused on the Dashboard.

## 1. Validate 1.0.7 in RimWorld

Run the remaining behavior and DLC checks in disposable colonies. Use `-Headless -QuitAfterBoot` for automated checks and reserve a separate run for controls that require the game UI. Record the game build, mod version, active DLC, save mode, result and relevant log output for each run.

| Area | Acceptance checks |
| --- | --- |
| Install and update | Verify the physical Pause key and confirm that the menu exposes the settings and favorites preserved from a 1.0.5 upgrade. Inspect the RC2 confirmation layout in the native renderer. |
| Combat & defense | Exercise the six remaining switches with supported equipment, including shields and ammunition. Confirm that actions affect the intended visible hostiles on the active map. Verify single-target capture, a full prison, cancellation and a change of active map before confirmation. |
| World & events | Verify the calendar controls in the panel. Check trader incidents, weather, fire removal, faction relations, teleport and reveal. |
| Save and reload | Check that the Checkpoints panel surfaces the verified Commitment-mode restriction. |
| Existing menus and dashboard | Smoke-test the live dashboard, colonist editor, basic cheats, item placement, research and construction. Check search, pinned actions, scrolling, tooltips and layout changes at different UI scales. |
| DLC | Exercise the trainer menu with the base game, each expansion on its own and all five enabled. Check Royalty psyfocus and the revised honor confirmation, Ideology certainty and fluid development, Biotech bandwidth and gene conflicts, eligible Anomaly project completion, and Odyssey fuel and launch readiness. |

Fix and retest any failures that prevent loading a save, affect the wrong target or map, break persistence, or cause recurring trainer errors. The release is ready when the clean install, 1.0.5 upgrade and compatibility checks pass on the builds advertised for the release.

## 2. Package and publish 1.0.7

1. If the code changes after candidate validation, rebuild with the .NET 10 SDK against the target game assemblies. Verify the project and manifest versions, package contents, license files and source attribution. Repeat the clean install and copied-save check against the new ZIP.
2. Finish the remaining compatibility checks before publication. Test each additional RimWorld build before listing it as supported. Evaluate RimWorld 1.6 separately if support is needed.
3. Publish the tested ZIP with release notes covering both new panels, the tested game builds and DLC combinations, and update instructions. Update the README download link and verify it resolves to the new release asset.

## 3. Prioritize improvements after release

1. Address issues from the release checks and player reports. Keep search and favorites focused on the exact action and show the reason when a prerequisite is missing.
2. Add reusable item presets for item, material and quantity. Preview the full selection before map placement.
3. Extend the existing dashboard with shortcuts from colony status and project summaries to the relevant controls where the release checks reveal gaps.
4. Scope DLC improvements around Biotech control groups, Anomaly project discovery and specific Odyssey launch blockers.

For each new action, verify its target, search entry, tooltip and unavailable state. Check save and reload for actions that change persistent state.
