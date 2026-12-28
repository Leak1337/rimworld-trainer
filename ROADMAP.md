# RimWorld Trainer roadmap

## Version 1.0.9

The trainer and colonist editor resize with the game and leave space for the learning helper. Automated tests exercised 20 layout combinations from 1280 x 720 to 1920 x 1080 and five resolution changes on RimWorld 1.7.5041 rev1065.

## Compatibility build 1.0.8

Built against **RimWorld 1.7.5041 rev1065** on Windows with zero warnings and errors. The extracted ZIP passed 89 headless checks with all five DLCs, including 115 UI draw passes and World & events actions. The copied colony save remained byte-identical.

## Published release 1.0.7

- **1.0.7** includes Combat & defense, World & events, reusable item presets, Dashboard shortcuts and expanded tools for all five DLCs. [Release notes and download](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.7)
- The Release build passed with zero warnings and errors. The ZIP contains the mod manifest, trainer and Harmony assemblies, trainer definitions, license files and source attribution.
- A fresh extraction of the release ZIP loaded a copied colony with all five DLCs. The headless run completed 115 menu draw passes and the calendar, fire and faction checks. The original save and its copy matched after testing.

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

## Instant capture follow-up · 6 December 2026

The Release build succeeded with zero warnings and errors. A headless run on RimWorld **1.7.5021 rev1365** loaded a copy of `Colonist Test` with all five DLCs active. The run verified single-target capture, a selected hostile that could not be captured, cancellation, loss of the active map, and rejection when the last suitable bed became occupied before confirmation. The captured pawn occupied the prison bed.

An interactive run used a separate copy of the same save on the same game build with all five DLCs. The visible panel showed the missing-bed warning and disabled **Instant capture**. A suitable bed enabled the button. The confirmation showed the selected pawn's name, **Go back** returned to the panel without changing the targets, and **Confirm** captured only that pawn and put them in the bed. The **Kill all enemies** preview then listed the two remaining visible enemies. Confirmation defeated both and the prisoner stayed alive. The test game was closed without saving. Both save copies and the original had identical hashes after testing.

## Headless combat follow-up · 6 December 2026

RimWorld **1.7.5021 rev1365** loaded a separate copy of `Colonist Test` in standard save mode with Trainer **1.0.7** and all five DLCs active. The run exited with code 0 and logged no trainer errors.

- **Kill all enemies** defeated the previously previewed hostile that stayed visible. It spared fogged hostiles, a hostile revealed after the preview, a visible hostile on a second loaded map, and a colonist. Switching to the second map before confirming rejected the entire pending action.
- **One Hit Kill** defeated a hostile after a colonist landed a hit. With the rule off, the same hit dealt nonlethal damage.
- **Indestructible Buildings** blocked hostile damage to a colony wall. The same hit reduced its hit points with the rule off.

## Item presets · 10 December 2026

The Items panel can save and load an item, its material and its quantity across colonies. Loading a preset fills the normal placement form. Presets with unavailable definitions remain visible and removable.

The Release build passed with zero warnings and errors. Three successful headless launches on RimWorld **1.7.5021 rev1365** used a copied standard save with all five DLCs. The checks covered legacy settings, saving and reloading presets across restarts, duplicate and invalid entries, unavailable definitions, menu removal, both item-panel layouts, exact material and quantity on placement, and quantities that span multiple stacks.

## Headless equipment checks · 10 December 2026

Trainer **1.0.7** ran on RimWorld **1.7.5021 rev1365** with all five DLCs and a separate copy of `Colonist Test` in standard save mode. The game exited with code 0 and logged no trainer errors.

- **Rapid Fire** reduced the assault rifle's aiming time from 60 to 15 ticks, the burst interval from 10 to 2 ticks, and cooldown from 1.700 to 0.425 seconds.
- **Perfect Aim** redirected a deliberately off-target assault-rifle projectile into the intended target. A solid barrier still blocked the cast.
- **Instant Reload** reduced the smokepop pack's native reload wait from 60 ticks to one. The job still consumed all 10 chemfuel to refill its charges.
- **Infinite Shield** restored a shield belt to full charge on its next tick and absorbed ranged damage without losing charge. Melee and EMP passed through, and EMP left the shield active. The shield resumed losing charge when the rule was disabled.

Each check also verified that the rule left the corresponding hostile equipment behavior unchanged.

## Headless World & events checks · 10 December 2026

Trainer **1.0.7** ran on RimWorld **1.7.5021 rev1365** in standard save mode with all five DLCs, a copy of `Colonist Test`, and a second loaded map. The final run exited with code 0 and logged no trainer errors.

- **Weather** transitioned from clear to rain over RimWorld's normal 4,000 ticks. Selecting weather from a menu opened before a map switch changed neither map.
- **Traders** spawned a non-hostile trade caravan and an orbital trade ship with stock on the active map. Canceling the caravan and switching maps before confirming the orbital trader spawned no traders.
- **Teleport** moved the selected colonist to a valid cell on the original map. Cancellation, occupied or fogged cells, out-of-bounds cells, and a map switch left the colonist in place.
- **Reveal current map** cleared all 1,603 fogged cells on the original map and left the second map's fog intact. Cancellation and a map switch preserved the fog on both maps.

A second headless run used the same build, DLC combination, save mode and two-map setup. It also exited with code 0 without trainer errors.

- **Calendar** advanced to the next local midnight and accepted 23:00. It rejected invalid input and left the date alone when the exact current hour was selected. The season control advanced 14 days from summer to the first local day of fall. Canceling or switching maps rejected the pending hour and season changes. Colony simulation ticks stayed the same.
- **Extinguish all fires** put out a ground fire and a fire attached to a colonist. Cancellation and a map switch left both maps' fires active. A confirmation applied to the fires in its preview, and a second confirmation cleared a fire started afterward. The fire on the other map stayed active.
- **Faction relations** set neutral, hostile and allied status in both directions. The tested faction's goodwill reached 0, −100 and +100 respectively. Direct changes also worked in both directions for a temporary faction without goodwill. The control worked without an active map, and cancellation and a faction becoming defeated before confirmation prevented changes.

## Menu consistency · 10 December 2026

Trainer menus share dropdown rows, form controls, status colors and scrollbar spacing. The dropdowns retain RimWorld's positioning, active and disabled options, compact mode and submenu handling.

The Release build passed with zero warnings and errors. A headless run with all five DLCs completed 115 draw passes, including all 17 main sections at three sizes, the five Dashboard tabs, searches, unavailable states, editor windows, forms and confirmations. The probe drew 155 themed dropdown rows and verified submenu selection. Calendar, fire and faction checks passed again on the same build.

## Combat and world action shortcuts

All nine combat actions and all thirteen world actions are available from search, All functions and Favorites. Shortcuts focus the existing control and scroll it into view. Blocked controls show their prerequisite, such as a selected colonist, an active map, or a fire to extinguish.

The Release build passed with zero warnings and errors. Two headless launches verified all 22 search destinations in a compact menu, confirmation for the focused reveal action, and preservation of old and new favorites across a game restart.

## Dashboard action shortcuts

The four Overview metrics and relevant widget headings offer direct links to trainer controls for colonist care, item placement, power, combat, research, buildings, weather and checkpoints.

The Release build passed with zero warnings and errors. A headless run verified all 19 links in wide and compact layouts, the original metric drill-down, prerequisite messages at the destination, and hidden shortcuts while arranging widgets. Opening a shortcut created no trainer action or confirmation.

## Biotech control groups

The Biotech panel now opens a mechanitor's groups and shows their mechs, work modes and bandwidth. The trainer uses RimWorld's own group assignment and work mode changes. The new action is available through search and favorites.

The Release build passed with zero warnings and errors. Two headless runs on RimWorld **1.7.5021 rev1365** used a copy of `Colonist Test` with all five DLCs. The checks covered compact and wide layouts, the missing-mechlink prerequisite, empty groups, confirmation and cancellation, and rejection after a map, destination group or work mode changed. Moving a mech kept its overseer and bandwidth use and let it inherit the destination work mode. A fresh process reloaded the test save and verified the groups, modes, overseer and bandwidth.

## Anomaly project overview

The Anomaly panel lists the game's 40 basic and advanced knowledge projects in the tested setup. It shows current knowledge and which requirements are met, including monolith activation, entity discovery and prerequisite research. Projects can be searched by name and filtered by availability.

A headless run on RimWorld **1.7.5021 rev1365** with all five DLCs checked the wide and compact layouts, the filters, and status changes after activation, prior research and discovery. It also checked the Ambient Horror and disabled-study settings. The existing completion controls still required confirmation and rejected a project that had been stopped after the preview.

The Release build passed with zero warnings and errors. A separate headless menu run completed 115 draw passes across all available sections.

## Odyssey gravship launch blockers

The Odyssey panel lists simultaneous launch blockers for the current map and ship. It identifies missing or disconnected equipment, console damage or inaccessible flooring, fuel shortfall, obstructed thrusters, remaining cooldown and pilot eligibility or access. RimWorld still checks the chosen route's actual fuel cost and range.

A headless run on RimWorld **1.7.5021 rev1365** with all five DLCs verified an unclaimed engine, missing equipment, simultaneous faults, a restricted map and a blocked pilot route. The test ship agreed with RimWorld's native readiness check at 10 chemfuel when the cooldown expired. The existing refill action worked on the connected tank and the checklist made no launch or fuel changes.

The Release build passed with zero warnings and errors. A separate headless menu run completed 115 draw passes across all available sections.

## Royalty title overview

The Royalty panel shows the selected colonist's held Empire title, next rank and remaining honor. It distinguishes automatic awards from bestowing ceremonies and explains the quest and throne room requirements. Bedroom and apparel expectations appear under the next rank's post-promotion requirements.

A headless run on RimWorld **1.7.5021 rev1365** with all five DLCs checked automatic and ceremonial ranks, hostile and defeated Empire states, the highest earnable title, and honor sufficient for several ranks. A real throne room changed from missing to valid in both the trainer overview and RimWorld's native quest check.

The Release build passed with zero warnings and errors. The honor grant and psyfocus refill passed their headless checks. A separate headless menu run completed 115 draw passes across all available sections.

## Ideology reform progress

The Ideology panel shows completed reforms, development points and the shortfall for the colony's fluid ideoligion. It lists eligible rituals and quest outcomes alongside conversion. Minority fluid ideoligions show their progress. Filling the shortfall applies to the primary fluid ideoligion.

A headless run on RimWorld **1.7.5021 rev1365** with all five DLCs verified the fluid requirement, point threshold, classic mode and the existing certainty action. The native reform editor spent the points, increased the next threshold and refreshed the trainer overview. The checks also distinguished the follower requirement for earning ritual points from the threshold to begin a reform.

The Release build passed with zero warnings and errors. A separate headless menu run completed 115 draw passes across all available sections.

## 1. Compatibility follow-ups

Run the remaining behavior and DLC checks in disposable colonies. Use `-Headless -QuitAfterBoot` for automated checks and reserve a separate run for controls that require the game UI. Record the game build, mod version, active DLC, save mode, result and relevant log output for each run.

| Area | Acceptance checks |
| --- | --- |
| Install and update | Verify the physical Pause key and confirm that the menu exposes the settings and favorites preserved from a 1.0.5 upgrade. Inspect a long scrollable confirmation in the native renderer. |
| Save and reload | Check that the Checkpoints panel surfaces the verified Commitment-mode restriction. |
| Existing menus and dashboard | Smoke-test the live dashboard, colonist editor, basic cheats, item placement, research and construction. Check search, pinned actions, scrolling, tooltips and layout changes at different UI scales. |
| DLC | Exercise the trainer menu with the base game, each expansion on its own and all five enabled. Check Royalty psyfocus and the revised honor confirmation, Ideology certainty and fluid development, Biotech bandwidth and gene conflicts, eligible Anomaly project completion, and Odyssey fuel and launch readiness. |

Fix and retest any failures that prevent loading a save, affect the wrong target or map, break persistence, or cause recurring trainer errors.

## 2. Package future releases

1. If the code changes after candidate validation, rebuild with the .NET 10 SDK against the target game assemblies. Verify the project and manifest versions, package contents, license files and source attribution. Repeat the clean install and copied-save check against the new ZIP.
2. Finish the remaining compatibility checks before publication. Test each additional RimWorld build before listing it as supported. Evaluate RimWorld 1.6 separately if support is needed.
3. Publish the tested ZIP with release notes covering the changes, compatibility and update instructions. Update the README download link and verify it resolves to the release asset.

## 3. Prioritize improvements after release

Address issues from the release checks and player reports. Keep search and favorites focused on the exact action and show the reason when a prerequisite is missing.

For each new action, verify its target, search entry, tooltip and unavailable state. Check save and reload for actions that change persistent state.
