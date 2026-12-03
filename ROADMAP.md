# RimWorld Trainer Roadmap

The next milestone is a public build that players can download, install, and use with any combination of the five official expansions. Keep the menu fast to scan as the action catalog grows, and make the target and outcome clear before actions that are difficult to reverse.

## 1. Validate Alpha 7 in game

Use **RimWorld 1.7.5021 rev1365** as the first test build. Record the exact build, active expansions, save mode, and result for each run. Early alphas were tested with all five expansions active together. Alpha 7 builds against the installed game assemblies, and its package, search, settings serialization, and checkpoint naming have offline checks. The new in-game flows still need playtesting.

| Setup | What to verify |
| --- | --- |
| Base game only | Open the trainer from the bottom bar and with a rebound hotkey. Check item placement, colonist actions, research, construction, checkpoint save and reload, and the absence of DLC actions. |
| Royalty only | Check honor and title progression, psyfocus refill, and unavailable controls for a pawn without a psylink. |
| Ideology only | Check certainty, fluid reformation points, and the disabled state in Classic mode. |
| Biotech only | Verify the one-time bandwidth bonus after reload and test adding, removing, and rejecting conflicting xenogenes. |
| Anomaly only | Complete an eligible basic and advanced project separately. Check that unmet requirements block completion. |
| Odyssey only | Refill connected tanks, leave disconnected tanks alone, and compare launch status with the pilot console. |
| All five expansions | Run each category in one save, then save and reload. Check search, tooltips, favorites, and sidebar scrolling at different UI scales. |
| Commitment mode | Check that the trainer explains why checkpoints are unavailable while other eligible actions still work. |

Repeat the action flows with invalidated targets, cancelled confirmations, and a switch between maps. Check that a checkpoint has its own file, that RimWorld can load it, and that the original save stays intact. Disable and re-enable a DLC to verify that its pinned actions become available again when it returns.

## 2. Verify update and release compatibility

1. Check Steam's stable and unstable RimWorld branches before setting the next release target. Test each advertised build separately and list its exact version and results.
2. Evaluate RimWorld 1.6 as a separate build target. Estimate the work needed for its runtime and game APIs before advertising support.
3. Test an update from the currently published ZIP with an existing colony save. Separately test an update from Alpha 7 to verify that tooltip settings, favorites, and checkpoint saves carry forward.
4. Build the release ZIP, test a clean install from that ZIP, and publish it with the game and DLC compatibility matrix. Verify the README's direct download against the published asset.

## 3. Make the menu scale

- Jump from a search result or favorite to the specific control within its category. Keep target selection and confirmation in the normal action flow.
- Show availability and its reason beside each action, including missing targets, prerequisites, and required expansions. Keep English hover help for effects and side effects.
- Split crowded sections into groups as new tools arrive. Test scrolling, keyboard focus, and text clipping at common UI scales.

## 4. Expand the action catalog

| Priority | Feature | First scope |
| --- | --- | --- |
| 1 | Resource presets | Save and reuse item, material, and quantity selections. Preview the full placement before choosing a cell. |
| 2 | Colony inspection | Show selected colonists, available construction targets, and active research in one view. Make each row link to the relevant controls. |
| 3 | DLC management tools | Extend the existing panels with mech control-group inspection, Anomaly project discovery status, and a breakdown of Odyssey launch blockers. |

Each added action needs a visible target, search keywords, an English explanation of its effect, and a test for unavailable targets. Actions that change saved state also need a save-and-reload check.
