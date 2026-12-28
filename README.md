# RimWorld Trainer 1.0.9

A single-player, in-game trainer for **RimWorld 1.7.5041 rev1065 (Waylith) on Windows**. Load a colony and click **Trainer** in the bottom bar. The dashboard can stay live while you play. Editing panels pause the game by default.

**[Download RimWorld Trainer 1.0.9 (ZIP)](https://github.com/Leak1337/rimworld-trainer/releases/download/v1.0.9/RimWorldTrainer.zip)** · [Release notes](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.9) · [All releases](https://github.com/Leak1337/rimworld-trainer/releases) · [Build 1.0.9 from source](#build-from-source) · [Install or update](#install-or-update)

## What's new in 1.0.9

- The trainer and colonist editor resize and reposition when the game resolution changes. Both use the game's UI scale and leave room for the learning helper when it appears.
- Short windows use a compact header. Hover over the title to see the game version and active expansions.
- The item spawner gives the amount label more room and expands the placement panel on wide screens.

Automated tests covered 1280 × 720, 1280 × 800, 1366 × 768, 1600 × 900 and 1920 × 1080 with all five DLCs enabled. Each size was checked with the learning helper on and off, in both pinned and normal mode.

## Features

| Feature | What it does |
| --- | --- |
| Live dashboard | Follow colonists, food, power and threats. Arrange widgets and configure resource alerts. |
| Basic cheats | Toggle twelve rules covering colonist needs, construction, crafting, research, carrying and electricity. |
| Colonist editor | Edit one or more colonists, lock values, and save reusable profiles or automation rules. |
| Colony tools | Spawn items from saved presets, repair buildings, recharge batteries, and create checkpoint saves. |
| Combat & defense | Set combat rules and preview capture or enemy defeat on the current map. |
| World & events | Manage raids, weather, the calendar, traders, fires, factions, and map actions. |
| DLC tools | Access dedicated tools for active Royalty, Ideology, Biotech, Anomaly and Odyssey expansions. |

## Install or update

1. Close RimWorld and extract `RimWorldTrainer.zip` into the `Mods` folder next to `RimWorld.exe`. The resulting path should be `Mods/RimWorldTrainer/About/About.xml`. For an update, replace the existing `RimWorldTrainer` folder.
2. Start the game, enable **RimWorld Trainer** in the main menu under **Mods**, and restart if prompted.
3. Load a colony and click **Trainer** in the bottom bar. Press **Esc** or right-click to cancel map targeting.

## Compatibility

Trainer 1.0.9 is built against the **RimWorld 1.7.5041 rev1065** Windows game assemblies. The ZIP bundles Harmony 2.4.3 with its license. DLC panels appear for active expansions. The item catalog lists supported haulable items and uses the game's loaded item definitions.

## Dashboard

The trainer opens on the **Overview** tab with four live metrics, the colony map, and the colonist roster. Click a metric to jump to details in **People**, **Stock**, or **Operations**. **System** contains performance, saves, and session history. Use **Edit layout** to drag widgets by their headings, resize or hide them with their menus, and create widgets from selected metrics. Layout and thresholds are stored in the trainer settings. **Options** includes compact spacing and a pin over the in-game UI.

Use the **›** buttons under the Overview metrics and in widget headings to jump directly to the matching trainer control. The destination shows any required selection, input, or confirmation.

Quick actions act on the map or the selected target. Clicking a colonist in the live roster opens the character editor. The resource monitor uses net stock movement for trends and forecasts. Player-set minimums override automatic reserves. Resource trends use samples saved with each home map.

Profiles are off by default and can enable automatic needs refills or battery charging. The selected profile is saved with the colony. The action counter, notification center and undo history cover the current session. Undo supports skill levels and passions while the target still matches the recorded change. Save comparisons require a dashboard snapshot for the same map, recorded by Trainer 1.0.1 or later.

The minimap and enemy radar use visible map cells and enemies. The mod monitor reads declared compatibility metadata. The Colony Score and Smart Colony Analyzer use explicit rules for stock, health, security, power and building condition.

See the [project roadmap](ROADMAP.md) for release checks and planned improvements.

## Basic cheats

Open **Trainer → Basic cheats** to toggle twelve rules individually. All rules start off in new and existing saves. Saving the colony also saves the switches.

- God Mode protects free colonists from damage and death. Infinite food keeps them fed and maintains a small reserve of simple meals on inhabited home maps. Fatigue, mood, pain, disease and mental breaks each have their own switch.
- Instant construction completes eligible plans using the trainer's normal construction rules. Instant research completes selected projects once they meet their requirements. Instant crafting uses the normal production flow and its ingredients.
- Unlimited carrying supports full native hauling stacks and removes practical caravan weight limits. Unlimited electricity supplies connected colony equipment and bypasses electrical outages on home maps.

## Trainer tools

### World & events

Start hostile raids with selected threat points or block automatic hostile raid incidents. Choose map weather, apply a persistent outdoor temperature offset, and advance the world calendar to a local hour or season. You can also spawn trade caravans or orbital traders, extinguish fires, change faction relations, teleport a colonist, reveal the active map, or multiply the running simulation speed. Map actions use the current map. The raid block and speed multiplier are saved with the colony.

### Combat & defense

**Combat & defense** has seven independent rules saved per colony. Instant Reload shortens the native reload action for supported equipment and still uses ammunition. Infinite Shield reduces shield depletion on compatible equipment. Perfect Aim directs projectiles toward the intended target and still respects targeting and line of sight.

**Kill all enemies** and **Instant capture** show a confirmation for visible enemies on the current map. Selecting a visible enemy limits capture to that pawn. **Instant capture** is unavailable when the selected enemy cannot be captured or no eligible target has a suitable free prisoner bed.

The trainer uses the dashboard's visual style throughout the menu. Basic cheats are grouped by purpose, the item catalog has a dedicated placement panel, and the colonist editor shows field names, values, and locks in separate columns.

The **Colony** panel shows the active map, the number of free colonists on it, and the current selection count. The sidebar groups shortcuts under **Quick access**, base-game actions under **Colony tools**, and active DLC panels under **Expansions**. Use **Find a function** to jump to a matching action, or press **Enter** in the search field to open the first available result.

Press **Pause** to open the trainer. Change this shortcut in RimWorld's keyboard configuration under **Main tabs → Toggle trainer tab**. **All functions** lists base-game actions and tools from active expansions. Select **Pin** next to an available action to keep a shortcut in **Favorites** across play sessions. Search results and favorites highlight the matching control or the prerequisite that needs attention.

Search and favorites include every action in **Combat & defense** and **World & events**. Search for a name such as **Rapid Fire**, **Trade caravan**, or **Reveal current map** to jump to that control. If a map, colonist, or other prerequisite is missing, the trainer shows the reason beside the control.

Hover over an action to see its scope and side effects in English. Use **Tooltips on/off** in the upper-right corner to hide or show trainer help. The setting is remembered when you reopen the trainer or restart the game.

### Colony

- **Repair selected buildings** restores the hit points of selected, player-owned buildings. Mechanical breakdowns still require repair.
- **Recharge batteries** fills player-owned batteries on the current map, including disconnected batteries.
- **Clean Home area** clears filth inside the Home area. Items and filth outside the area stay in place.

### Items

Search by the item's display name or internal ID. Choose an amount and, when available, a material. Click **Choose map cell**, then select a cell. The trainer returns to **Items** after placement or cancellation, keeps the selection, and reports how many items were placed.

Use **Save preset** to keep the current item, material and amount across colonies and restarts. Open **Presets** to load a selection or choose **Remove a preset…**. Loading fills the placement panel so you can review or adjust the selection before choosing a cell. Presets that require missing item or material definitions appear as unavailable and can still be removed.

### Checkpoints

Open **Trainer → Checkpoints → Save checkpoint** and confirm the filename to create a separate timestamped save. To restore it, select **Load game** in RimWorld and choose the matching **Trainer checkpoint** entry. Checkpoints require a colony that allows manual saves.

### Colonists

Open **Trainer → Colonists** and choose a free colonist on the current map. If one colonist was selected when you opened the trainer, the panel uses them as the starting target.

- **Heal injuries** removes temporary injuries. Scars, missing body parts, and illnesses remain.
- **Refill needs** tops up food, rest, recreation, and comfort.
- **Set level** changes a single enabled skill's base level from 0 to 20 and resets progress toward its next level. The panel shows the effective level separately so aptitude bonuses and penalties remain visible.
- **Set skill passion** changes the selected enabled skill to no, minor, or major passion while preserving its level and XP.

#### Colonist editor

Open **Trainer → Colonists → Open colonist editor**. Select one or more colonists on the left. Choose a category, filter its fields, then select a row to compare its live value with the original tracked value. **Apply** changes every selected colonist with that field. **Lock** keeps supported fields at the chosen value as the game runs. The editor pauses the game by default. Switch to **Live updates** to watch the values as the game runs.

Each colonist has a profile in the current save. **Undo** and **Redo** cover changes made through editable fields in the current session while the relevant live values still match. **Reset profile** restores tracked baselines and removes profile rules. Actions in the category menus can change game state directly. Their confirmation dialog identifies the target and operation.

**Copy** captures editable fields from the first selected colonist. **Paste** applies compatible fields to the selection. **Templates / JSON** saves a portable profile under `TrainerProfiles` in RimWorld's save-data folder. It supports file and clipboard import. **Spawn colonist** can generate a pawn with a chosen age, gender, and minimum enabled skill level.

**Duplicate** generates a new pawn of the same kind and copies editable settings, supported health conditions, genes, immunity progress, and carried gear. Choose whether to copy parents or all direct relationships. The latter uses RimWorld's relationship APIs and can affect pawns related to the original. Pregnancy and ownership links use separate game state.

In **Work and schedule**, choose **Restrict scheduled work to an activity** to assign one work giver to a colonist. The game still checks for a valid target and follows its normal non-work routines. **Assign work at a target** runs the selected worker against a map cell or thing. **Finish or advance the current work step** advances supported production, construction, plants, smoothing, or timed work while preserving RimWorld's finish actions and later steps.

Open **Automation → Actions → Edit automation rules** to combine triggers, actions, and a cooldown for each colonist. For example, choose **Need below threshold** with **Food** at 35%, and **Fill a need** with **Food**. You can apply the resulting rule list to multiple colonists. A need lock takes precedence over an automation refill.

Equipment actions can copy inventories and equipment to other selected colonists. Equipment sets can be saved to a file in `TrainerEquipmentSets` or exported as clipboard JSON. Gear copies preserve supported item definitions, material, stack size, quality, condition, and taint.

DLC categories appear when their expansions are active. Skills, needs, gear, genes, traits, implants and pawn statistics use definitions loaded by the current game. **Advanced** includes immunity, ability cooldowns, and fixed values for loaded pawn stats. Leave the fixed value blank to let RimWorld calculate that stat normally. For pawns that can fly, **Odyssey** also shows editable flight timers when they apply.

### Research and construction

- **Finish current project** completes the active regular research project once its usual requirements are met. Start a project in RimWorld's Research tab, then review and confirm it in the trainer.
- **Finish selected plans** completes the selected player-owned building blueprints and unfinished frames on the current map. The trainer previews eligible plans and the builder it will use. The site needs suitable terrain, a clear footprint, and an eligible colonist. The action skips remaining work and materials and uses up any materials already delivered.

### DLC tools

- **Royalty** shows the selected colonist's current Empire title, next rank and remaining honor. It lists the ceremony and throne room requirements, plus the bedroom and apparel expectations that apply after promotion. The panel can also grant 5 Empire honor using RimWorld's usual title rules and refill psyfocus for a colonist with a psylink.
- **Ideology** shows the fluid ideoligion's completed reforms, current development points and the points missing for the next reform. It lists ways to earn points and shows when the next reform is available. **Fill development points** fills the gap for the colony's primary fluid ideoligion. Start the reform in RimWorld's Ideology tab. **Restore certainty** still works for the selected colonist's current ideoligion.
- **Biotech** lists a mechanitor's groups, assigned mechs and bandwidth under **Control groups**. Select a mech to move it to another group, or set a work mode for the whole group. Both changes require confirmation and are saved with the colony. A colonist with a mechlink can also receive a one-time +20 bandwidth bonus. The gene editor adds or removes supported xenogenes with confirmation, checks conflicts and dependencies, and preserves inherited genes.
- **Anomaly** lists basic and advanced projects, including locked and undiscovered ones, with their knowledge progress. Search by project name or filter by availability and select a project to see which requirements are met. To complete a project with the trainer, first start it in RimWorld's Anomaly research tab.
- **Odyssey** lists the gravship's current launch blockers together. Check the launch site, engine, connected substructure, pilot console, fuel, thrusters, cooldown and pilot access. The panel shows how much chemfuel is missing for the initial launch check and can refill connected, functioning tanks. Choose the pilot and destination at the pilot console, where RimWorld checks fuel and range for the route.

## Build from source

Install the .NET 10 SDK and point the build at your RimWorld 1.7 installation directory.

```powershell
dotnet build .\src\RimWorldTrainer.csproj -c Release "-p:RimWorldDir=C:\Path\To\RimWorld"
```

Copy `artifacts/RimWorldTrainer` to the game's `Mods` directory. The build references game assemblies from your local installation.

## License and attribution

Original project: [Leak1337/rimworld-trainer](https://github.com/Leak1337/rimworld-trainer).

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.
