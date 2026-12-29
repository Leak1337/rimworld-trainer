# RimWorld Trainer

<div align="center">

[![Download RimWorld Trainer v1.0.9](https://img.shields.io/badge/Download-v1.0.9%20ZIP-238636?style=for-the-badge)](https://github.com/Leak1337/rimworld-trainer/releases/download/v1.0.9/RimWorldTrainer.zip)

**[Direct download — RimWorldTrainer.zip](https://github.com/Leak1337/rimworld-trainer/releases/download/v1.0.9/RimWorldTrainer.zip)** · [Nexus Mods](https://www.nexusmods.com/rimworld/mods/907) · [Release notes](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.9) · [All releases](https://github.com/Leak1337/rimworld-trainer/releases)

[Features](#features) · [Installation](#installation--updates) · [Controls](#keyboard-shortcuts) · [Troubleshooting](#compatibility--troubleshooting) · [Development](#development) · [License](#license--attribution)

</div>

An in-game, single-player trainer for RimWorld. Keep an eye on your colony through a live dashboard, manage individual colonists, spawn supplies, deal with construction and research, or change the rules of your colony when you choose. Everything is available from the game's own **Trainer** button — no separate trainer application to run.

| | |
| --- | --- |
| **Trainer version** | [v1.0.9](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.9) |
| **Tested game build** | RimWorld 1.7.5041 rev1065 (Waylith) |
| **Platform / mode** | Windows / single-player |
| **Open the menu** | **Trainer** on the bottom bar or <kbd>Pause</kbd> (rebindable) |
| **Expansions** | Base game and dedicated tools for active Royalty, Ideology, Biotech, Anomaly and Odyssey DLCs |
| **Dependency** | Harmony 2.4.3 is included in the release ZIP |

## What's new in v1.0.9

- The trainer and colonist editor adapt their size and position when the game resolution changes, taking the game's UI scale and learning helper into account.
- Short windows use a compact header. Hover over the title to see the game version and active expansions.
- The item spawner has more space for the amount label and placement controls on wide screens.

Automated layout checks covered five resolutions from 1280 × 720 to 1920 × 1080 with all five DLCs enabled. See [Compatibility & troubleshooting](#compatibility--troubleshooting) for the exact validation scope.

## Features

All features are grouped below so you can see exactly what the trainer offers without opening the detailed reference. Individual actions can still depend on the selected pawn, active map, loaded content and native game requirements.

### Dashboard & colony management

| Area | Available tools |
| --- | --- |
| **Live Overview** | People, Stock, Operations and System drill-down; live colonist, food, power and threat metrics; colonist roster with direct editor access. |
| **Colony monitoring** | Needs, resources and stock trends, player-set reserves, food supply, power, research, buildings, weather and performance. |
| **Planning & analysis** | Colony Score, Smart Colony Analyzer, threat level, configurable Smart Alerts, colony minimap, enemy radar and save-snapshot comparisons. |
| **Session & settings** | Session timer, cheat counter, notification center, supported undo history, recent saves, automation monitor, current game/map connection status, DLC overview and declared mod compatibility metadata. |
| **Customization** | Movable, resizable and hideable widgets; custom metrics; compact layout, pinned dashboard, function search, favorites and English tooltips. |
| **Automatic profiles** | Colonist care, battery reserve and combined colony support profiles; disabled until selected. |

### Basic cheats (12 independent rules)

| Category | Independent toggles |
| --- | --- |
| **Health & protection** | God Mode · No pain · No diseases |
| **Needs & mental state** | Infinite food · No fatigue · Maximum mood · No mental breaks |
| **Work & progression** | Instant construction · Instant research · Instant crafting |
| **Carrying & power** | Unlimited carrying · Unlimited electricity |

These switches start off in new and unconfigured saves. Crafting still needs its ingredients, and research/construction respect the applicable prerequisites.

### Items, colony, research & saves

- **Item spawner:** Search by name or internal ID; select item, material and quantity; place on the map; save, load and remove reusable item presets.
- **Buildings and utilities:** Repair selected player-owned buildings, recharge batteries (including disconnected batteries), and clean the Home area.
- **Colonist quick actions:** Heal temporary injuries, refill needs, set an enabled skill's base level and change its passion.
- **Research:** Finish the active regular project once its requirements are met.
- **Construction:** Preview and finish eligible selected blueprints and unfinished frames with a valid builder and site.
- **Checkpoints:** Create separate timestamped saves and restore through the native Load game screen (not available when manual saves are disabled).

### Colonist editor — individual & batch editing

Select one or several free colonists on the current map. Edit applicable fields, inspect original and live values, lock supported fields, or manage saved profiles. Some actions operate on the selected pawn only; others apply to multiple eligible targets.

| Editor category | Fields & actions |
| --- | --- |
| **Identity** | First name, last name, nickname, biological/chronological age, gender, personal title, body type, head type, hair style/color, skin color, beard, face/body tattoos, childhood/adulthood backstories, traits and faction changes. |
| **Skills** | Base level, XP toward next level, XP today, passion, minimum skill level, prevent skill decay and learning multiplier. |
| **Needs and mood** | Editable need levels, automatic refill and threshold, full rest/recreation/comfort/beauty, prevent/end mental breaks, remove negative memories, add positive memories, start inspirations and edit existing drug tolerance. |
| **Health** | Prevent death and aging, prevent blood loss, suppress dependency/withdrawal, heal fresh injuries automatically, pain sensitivity, immunity gain, natural healing, toxic resistance and capacity multipliers; inspect/restore body parts, install compatible implants or replacements, remove conditions, diseases, infections, addictions, withdrawal and existing blood loss. |
| **Work and schedule** | Override disabled work/skill tags, suppress fleeing, global and per-stat work multipliers, product quality offset, work priorities, single work type/activity focus, 24-hour schedule, stop/finish current activity, advance supported work steps, assign target work, give supported manual jobs and teleport to a map cell. |
| **Combat** | Per-pawn God Mode and one-hit kill, automatic drafted healing, melee/ranged/incoming/fire damage, weapon range, ranged cooldown, armor penetration, shooting accuracy, dodge, aiming time and stun-duration multipliers. |
| **Equipment** | Prevent passive apparel wear, unlimited carrying and capacity multiplier; edit/drop/repair carried items, stack size, quality, supported material and taint; add inventory items, equip/replace weapons and apparel, copy gear between pawns, save/equip/import equipment sets (file or clipboard). |
| **Advanced** | Edit existing immunity progress, supported ability cooldowns, existing health-condition severity and fixed loaded pawn stats; inspect loaded abilities. |
| **Automation** | Create per-colonist trigger/action/cooldown rules and apply compatible rules to multiple colonists. |

**Profile and roster tools:** Compare original/live values, Apply, Lock/Unlock, Copy/Paste compatible fields, Undo/Redo supported changes, Reset profile, Templates/JSON file and clipboard import/export, Spawn colonist, Duplicate including supported gear/genes/health and optional relationship copying; paused editing or Live updates.

### Combat & defense

| Persistent rules | Direct map actions |
| --- | --- |
| One Hit Kill | Kill all enemies — preview visible hostiles first. |
| Rapid Fire | Instant capture — preview eligible visible enemies; a suitable free prisoner bed is required. |
| Perfect Aim | |
| No Friendly Fire | |
| Instant Reload | |
| Infinite Shield | |
| Indestructible Buildings | |

Combat rules respect their supported scope. Instant Reload still consumes ammunition; Perfect Aim still respects targeting and line of sight.

### World & events

- **Raids:** Start a raid with selected threat points; block automatic hostile raids.
- **Environment:** Set weather; apply/reset map temperature offset; set local hour; set local season; extinguish all fires.
- **Trade & faction relations:** Spawn a trade caravan or an orbital trader; change faction relationships.
- **Map tools:** Teleport colonist; reveal the current map.
- **Simulation:** Select simulation speed up to 5× while preserving the pause state.

### Expansion features

The following tools appear only when their respective DLC is active. The colonist editor also checks each pawn's eligibility; not every field/action applies to every pawn.

| DLC | Colony/expansion panel | Additional colonist editor tools |
| --- | --- | --- |
| **Royalty** | Empire title progress, next rank and missing honor, title/ceremony/throne-room/apparel/bedroom requirements; grant 5 honor; refill psyfocus for eligible colonists. | Edit psyfocus and neural heat, set psylink level, unlock a psycast, grant or change royal titles. |
| **Ideology** | Fluid ideoligion reform progress and requirements; fill missing development points; restore certainty. | Edit ideology, certainty and certainty-loss multiplier; assign/remove ideology roles; run a conversion attempt. |
| **Biotech** | Inspect mechanitor control groups, mechs and bandwidth; reassign mechs; set group work mode; one-time +20 bandwidth boost; add/remove eligible xenogenes. | Displayed xenotype, eligible xenogene and inherited-gene editing, replace a xenotype's package, mechanitor bandwidth bonus, hemogen, fertility multiplier, eligible pregnancy start/edit/removal, and child growth points. |
| **Anomaly** | Basic/advanced knowledge project overview, discovery/availability filters, knowledge and prerequisites, finish eligible selected basic/advanced research. | Transform into/revert an eligible ghoul, remove Anomaly conditions, add/remove supported Anomaly abilities. |
| **Odyssey** | Gravship launch-blockers checklist and initial fuel shortfall; refill connected functioning tanks. | Applicable pawn stats (effective value, multiplier and fixed value), inspect Odyssey stats, take off/land where valid and edit supported flight timers. |

Most persistent rules begin disabled unless you previously enabled them in the current save. Quick actions affect the chosen target or map. The trainer shows prerequisites and asks for confirmation on supported destructive actions.

## Installation & updates

<a id="install-or-update"></a>

1. Close RimWorld and back up your colony.
2. Download [RimWorldTrainer.zip](https://github.com/Leak1337/rimworld-trainer/releases/download/v1.0.9/RimWorldTrainer.zip) from GitHub or the [Nexus Mods page](https://www.nexusmods.com/rimworld/mods/907).
3. Extract the **RimWorldTrainer** folder into the game's `Mods` folder, next to `RimWorld.exe`. The resulting structure should look like this:

   ```text
   RimWorld/
   └── Mods/
       └── RimWorldTrainer/
           ├── About/
           │   ├── About.xml
           │   └── Harmony-LICENSE.txt
           ├── Assemblies/
           │   ├── RimWorldTrainer.dll
           │   └── 0Harmony.dll
           ├── Defs/
           ├── LICENSE
           └── NOTICE
   ```

4. Start RimWorld, enable **RimWorld Trainer** in the main menu under **Mods**, and restart if prompted.
5. Load a colony and click **Trainer** on the bottom bar. Start with **Overview** or use **Find a function** to jump directly to a tool.

**Updating:** Close the game and replace the old `Mods/RimWorldTrainer` folder with the newly extracted folder. Avoid leaving duplicate copies of the trainer in the Mods directory. Confirm the trainer version and game build before loading a colony.

> [!IMPORTANT]
> Use a backed-up colony, especially before mass edits, calendar changes, duplication or destructive actions. Some changes are permanent once you save the colony. Session undo is not a full save restore.

## Keyboard shortcuts

| Control | Action |
| --- | --- |
| <kbd>Pause</kbd> | Opens the trainer. Change this binding under **Main tabs → Toggle trainer tab** in RimWorld's keyboard configuration. |
| <kbd>Enter</kbd> | Opens the first available result when the trainer's function search field is focused. |
| <kbd>Esc</kbd> / right-click | Cancels map-cell targeting. |

Use the **Trainer** bottom-bar button if your Pause binding conflicts with another mod or keyboard action. The dashboard can stay live while you play; editing panels pause the game by default. The colonist editor also supports **Live updates**.

## Feature reference

The sections below explain the individual tools and their important limits. Expand the details you need.

<details>
<summary><strong>Dashboard, search, favorites & resource monitoring</strong></summary>

### Dashboard

The trainer opens on **Overview** with four live metrics, a colony map and the colonist roster. Click a metric to drill down into **People**, **Stock** or **Operations**. **System** contains performance, saves and session history.

- **Edit layout** moves widgets by their headings, resizes or hides them through their menus and creates widgets for selected metrics. **Options** provides compact spacing and a pin over the in-game UI.
- **Quick actions** affect the map or selected target. The **›** buttons under Overview metrics and widget headings jump to the matching control and show any required input, selection or confirmation. Clicking a colonist on the roster opens the character editor.
- **Resource monitoring** calculates trends from net stock movement. Player-set minimums override automatic reserves; samples are saved with each home map.
- **Profiles** are off by default. Optional profiles automatically refill colonist needs or recharge batteries. Your active profile is saved with the colony.
- **Session history and notifications** track recent actions. Dashboard undo supports skill levels and passions while the target still matches the recorded change. Save comparisons require a dashboard snapshot for the same map recorded by Trainer 1.0.1 or later.
- **Minimap and enemy radar** use visible cells and enemies. The mod monitor reads declared compatibility metadata. Colony Score and Smart Colony Analyzer use explicit stock, health, security, power and building-condition rules; they do not prove compatibility with every mod.

Use **All functions** to browse the base-game tools and active expansions. Search by an action name (for example **Rapid Fire**, **Trade caravan** or **Reveal current map**), then select the result. **Pin** keeps an available action in **Favorites** across play sessions. Searching for an action or opening a shortcut focuses its existing control; it does not execute it. If the required map, pawn or another prerequisite is missing, the trainer explains why the action is unavailable.

English tooltips describe an action's scope and side effects. **Tooltips on/off** in the upper-right corner is remembered across reopenings and game restarts.

</details>

<details>
<summary><strong>Basic cheats — all 12 rules</strong></summary>

### Basic cheats

Open **Trainer → Basic cheats**. Each rule is independent and is saved with the colony.

| Rule | Effect |
| --- | --- |
| God Mode | Protects free colonists from damage and death. |
| Infinite food | Keeps free colonists fed and maintains a small reserve of simple meals on inhabited home maps. |
| No fatigue | Keeps colonists' rest full. |
| Maximum mood | Keeps colonists' mood full. |
| No pain | Suppresses pain from injuries or illness. |
| No diseases | Prevents or clears supported illnesses on free colonists. |
| No mental breaks | Prevents new mental breaks on free colonists. |
| Instant construction | Finishes eligible plans using the trainer's construction rules on player home maps. |
| Instant research | Finishes selected projects once the usual requirements are met. |
| Instant crafting | Speeds production through the game's normal workflow; ingredients are still needed. |
| Unlimited carrying | Supports full native hauling stacks and removes practical caravan weight limits. |
| Unlimited electricity | Supplies connected colony equipment and bypasses electrical outages on home maps. |

New and previously unconfigured saves begin with all rules switched off. Disabled rules leave normal behavior in place.

</details>

<details>
<summary><strong>Colonists — healing, skills, editing, templates & automation</strong></summary>

### Colonists

In **Trainer → Colonists**, select a free colonist on the current map. If one colonist was selected when the trainer opened, that pawn becomes the initial target.

- **Heal injuries** removes temporary injuries. Scars, missing body parts and illnesses remain.
- **Refill needs** tops up food, rest, recreation and comfort.
- **Set level** changes an enabled skill's base level from 0 to 20 and resets progress toward the next level. The effective level is displayed separately, keeping aptitude bonuses and penalties visible.
- **Set skill passion** changes the selected enabled skill to no, minor or major passion while preserving level and XP.

#### Colonist editor

Choose **Open colonist editor** to work on one or more colonists. Use the categories and field filter, compare the live and tracked original values, then select **Apply** to change every selected pawn that has the field. **Lock** keeps supported fields at the chosen value while the game runs.

| Tool | Behavior |
| --- | --- |
| **Undo / Redo** | Covers editable-field changes in the current session while the relevant live values still match. |
| **Reset profile** | Restores tracked baselines and removes the colonist's profile rules. |
| **Copy / Paste** | Copies editable fields from the first selected pawn and applies compatible fields to the selection. |
| **Templates / JSON** | Saves portable profiles under `TrainerProfiles` in RimWorld's save-data folder; supports file and clipboard import. |
| **Spawn colonist** | Generates a pawn with a chosen age, gender and minimum enabled skill level. |
| **Duplicate** | Creates a new pawn of the same kind, copying editable settings, supported health conditions, genes, immunity progress and carried gear. Choose whether to copy parents or all direct relationships. |

Relationship duplication uses RimWorld's own relationship APIs and can affect pawns related to the original. Pregnancy and ownership links use separate game state. Category actions that directly change game state show a confirmation identifying their target and operation.

**Work and schedule:** Restrict scheduled work to an activity, assign work at a selected target or finish/advance the current supported work step. RimWorld still requires a valid target and follows its normal non-work routines. Supported production, construction, plants, smoothing and timed work preserve native finish actions and later steps.

**Automation:** Under **Automation → Actions → Edit automation rules**, combine triggers, actions and a cooldown for each colonist. For example, **Need below threshold → Food (35%) → Fill a need → Food** refills low food. Apply the rule list to multiple colonists if desired. A need lock takes precedence over an automation refill.

**Equipment:** Copy inventory and equipment to other selected colonists. Save equipment sets to `TrainerEquipmentSets` or export clipboard JSON. Supported copies retain item definition, material, stack size, quality, condition and taint.

DLC categories appear when their expansions are active. Skills, needs, gear, genes, traits, implants and pawn statistics use definitions loaded by the current game. **Advanced** includes immunity, ability cooldowns and fixed values for loaded pawn stats. Leave a fixed value blank to let RimWorld calculate that stat normally. With Odyssey active, applicable flying pawns also have editable flight timers.

</details>

<details>
<summary><strong>Items, colony maintenance, research, construction & checkpoints</strong></summary>

### Items

Search by display name or internal item ID. Choose an amount and, when available, a material. Select **Choose map cell** and click a cell. On placement or cancellation, the trainer returns to the Items panel, retains the selection and reports the quantity placed.

**Save preset** keeps the item, material and amount across colonies and restarts. The **Presets** menu loads or removes saved entries; loading fills the normal placement form so that you can review or adjust it. Presets with missing definitions remain visible as unavailable and can still be removed.

### Colony

- **Repair selected buildings:** Restores hit points of selected, player-owned structures. Mechanical breakdowns still require repair.
- **Recharge batteries:** Fills player-owned batteries on the current map, including disconnected ones.
- **Clean Home area:** Clears filth inside the Home area without moving items or changing filth outside it.

The panel displays the active map, free colonists on it and the current selection count. The sidebar separates quick access, colony tools and active expansions.

### Research and construction

**Finish current project** completes active, regular research once its normal requirements are met. Start a project in RimWorld's Research tab, then review and confirm the trainer action.

**Finish selected plans** completes selected player-owned blueprints and unfinished frames on the current map. The preview shows eligible plans and the builder. The site still needs suitable terrain, a clear footprint and an eligible colonist. Remaining work and materials are skipped; materials already delivered are consumed.

### Checkpoints

Open **Trainer → Checkpoints → Save checkpoint** and confirm the filename to create a separate timestamped save. To restore it, select **Load game** in RimWorld and choose the matching **Trainer checkpoint** entry. Colonies that disallow manual saves, such as Commitment mode, cannot use this feature.

</details>

<details>
<summary><strong>Combat & defense — seven rules and two map actions</strong></summary>

### Combat & defense

| Rule | Effect |
| --- | --- |
| One Hit Kill | Defeats hostile pawns hit by your combat units. |
| Rapid Fire | Shortens ranged aiming, burst intervals and recovery. |
| Perfect Aim | Directs projectiles toward the intended target while respecting targeting and line of sight. |
| No Friendly Fire | Blocks allied damage to units and buildings. |
| Instant Reload | Shortens the native reload delay on supported equipment; ammunition is still consumed. |
| Infinite Shield | Keeps compatible equipped shields charged. |
| Indestructible Buildings | Blocks supported damage to colony structures. |

Each rule is independent and saved per colony.

**Kill all enemies** previews visible hostiles on the current map. **Instant capture** previews eligible visible hostiles and needs suitable free prisoner beds. Selecting a visible enemy limits capture to that pawn. If a target is ineligible or no suitable bed is free, the button is unavailable. Map changes or a stale target can invalidate the pending confirmation.

</details>

<details>
<summary><strong>World & events — raids, weather, trade, calendar and map actions</strong></summary>

### World & events

- **Raids:** Start a hostile raid with selected threat points, or block automatic hostile raid incidents. Trainer-started raids can still run when automatic raids are blocked.
- **Weather and temperature:** Select map weather or apply a persistent outdoor temperature offset to the active map.
- **Calendar:** Advance the world calendar to a local hour or an available season.
- **Trade:** Spawn trade caravans or orbital traders.
- **Fires and factions:** Extinguish fires or change faction relations.
- **Map tools:** Teleport a selected colonist to a valid map cell or reveal the active map.
- **Simulation speed:** Select a multiplier up to 5×; the game still stops ticking when paused.

Map actions use the current map. The raid block and simulation speed multiplier are saved with the colony.

</details>

<details>
<summary><strong>Expansion tools — Royalty, Ideology, Biotech, Anomaly & Odyssey</strong></summary>

### DLC tools

Only panels for active expansions are shown. Each panel keeps the native game's relevant prerequisites rather than automatically unlocking every action.

| Expansion | Features and limits |
| --- | --- |
| **Royalty** | Review the selected colonist's current Empire title, next rank and remaining honor, ceremony and throne-room requirements, and post-promotion bedroom/apparel expectations. Grant 5 Empire honor through RimWorld's native title rules or refill psyfocus for a colonist with a psylink. |
| **Ideology** | See a fluid ideoligion's completed reforms, development points, missing points and ways to earn them. **Fill development points** fills the gap for the colony's primary fluid ideoligion; begin the actual reform in the Ideology tab. **Restore certainty** applies to the selected colonist's current ideoligion. |
| **Biotech** | View mechanitor groups, assigned mechs and bandwidth; move a mech between groups or set a group's work mode with confirmation. A colonist with a mechlink can receive a one-time +20 bandwidth bonus. Add or remove supported xenogenes with confirmation and conflict/dependency checks, preserving inherited genes. |
| **Anomaly** | Search and filter basic and advanced knowledge projects, including locked and undiscovered ones. Review progress and requirements. Start a project in the game's Anomaly research tab before completing it through the trainer. |
| **Odyssey** | Inspect gravship launch blockers: site, engine, connected substructure, pilot console, fuel, thrusters, cooldown and pilot access. See the initial chemfuel shortfall or refill connected functioning tanks. Choose the pilot and destination at the pilot console, where RimWorld still checks actual route cost and range. |

</details>

## Screenshots & mod page

The trainer is listed on [Nexus Mods](https://www.nexusmods.com/rimworld/mods/907). For the exact release and files, use the [GitHub release page](https://github.com/Leak1337/rimworld-trainer/releases/tag/v1.0.9). No static screenshot files are tracked in this repository at the moment.

## Compatibility & troubleshooting

**v1.0.9 is built against the Windows RimWorld 1.7.5041 rev1065 assemblies.** The mod manifest targets 1.7. Other revisions, older major versions, non-Windows game installations, multiplayer and arbitrary mod combinations are not claimed as tested.

| Problem | What to check |
| --- | --- |
| Trainer button is missing | Make sure `Mods/RimWorldTrainer/About/About.xml` exists, enable RimWorld Trainer in Mods and restart. Check that the release folder is not nested inside another ZIP folder. |
| Hotkey does not open the panel | Use the Trainer bottom-bar button or rebind **Main tabs → Toggle trainer tab**. |
| DLC panel is missing | Confirm the expansion is owned, installed and active in the game's mod configuration. |
| Tool is disabled | Read the reason in the control or search result. Some actions need a selected free colonist, a valid cell, the active map or other native requirements. |
| An item preset is unavailable | The relevant item or material definition may no longer be loaded. Load the required content again or remove the preset. |
| Checkpoint is unavailable | Manual saving must be allowed in the current colony. Use RimWorld's native save controls. |
| Game/mod errors after an update | Check the exact game revision before trying a fresh ZIP. Reproduce in a disposable colony, then report the relevant error and mod list. |

<details>
<summary><strong>Verified release checks and known limits</strong></summary>

- **1.0.9:** Automated layout checks exercised 1280 × 720, 1280 × 800, 1366 × 768, 1600 × 900 and 1920 × 1080, with the learning helper on/off and pinned/normal mode — 20 combinations and five resolution changes on the target game revision, all five DLCs enabled.
- Previous releases were tested with fresh ZIP extractions, copied saves, all DLCs enabled and individual expansions; the [roadmap](ROADMAP.md) records the exact revisions and which behavior was tested.
- The roadmap distinguishes headless draw/behavior probes from interactive tests. In the earlier interactive check the bottom-bar button and a rebound key worked; the automated physical default Pause key check was not conclusive.
- The catalog uses the game's loaded haulable item definitions. Supported items, materials and pawn fields depend on the active game content.
- Save/reload testing and state guards are not a guarantee of compatibility with every mod. Keep backups when changing persistent game state.

</details>

<details>
<summary><strong>What gets saved?</strong></summary>

| Scope | Stored information |
| --- | --- |
| **Trainer settings** | Favorites, tooltips, dashboard layout and alert thresholds, item presets. |
| **Colony save** | Basic and combat rules, selected dashboard profile, raid blocking, speed multiplier, colonist profiles and automation, map temperature offsets. Resource trend samples are saved per home map. |
| **Current session** | Action counter, notification center and undo/redo history. |
| **Portable files** | Colonist templates under `TrainerProfiles`; equipment templates under `TrainerEquipmentSets` in the game's save-data folder. |

A setting lock or automatic rule can continue to affect the game after the menu is closed. Review active switches and profiles before saving. Undo supports specific recorded edits while the recorded state still matches; checkpoints and ordinary save backups are the way to restore a whole colony.

</details>

## Development

<a id="build-from-source"></a>

The project is written in C# for .NET 10 and uses RimWorld's mod interface and Harmony. The release builds against assemblies from your own local game installation.

<details>
<summary><strong>Build from source & package</strong></summary>

### Build from source

**Requirements:** .NET 10 SDK and a local RimWorld 1.7 installation containing `Assembly-CSharp.dll` and `UnityStubs.dll`. The game assemblies are not bundled in the source repository.

From the repository root in PowerShell:

```powershell
git clone https://github.com/Leak1337/rimworld-trainer.git
cd rimworld-trainer
dotnet build .\src\RimWorldTrainer.csproj -c Release "-p:RimWorldDir=C:\Path\To\RimWorld"
```

The project's build target stages the installable mod in `artifacts/RimWorldTrainer` including the trainer assembly, Harmony 2.4.3, mod definitions and license/notice files. Copy that entire folder to the game's `Mods` directory for testing, or package it from the repository root:

```powershell
Compress-Archive -Path .\artifacts\RimWorldTrainer -DestinationPath .\artifacts\RimWorldTrainer.zip
```

Do not distribute the game's assemblies or game files.

| Path | Purpose |
| --- | --- |
| [src/](src/) | C# trainer source and build project. |
| [mod/](mod/) | RimWorld mod manifest and definitions. |
| [ROADMAP.md](ROADMAP.md) | Detailed verification history, compatibility follow-ups and release checklist. |
| `artifacts/RimWorldTrainer/` | Generated installable mod (not tracked by Git). |

### Testing changes

Build against the target game revision, test a fresh extracted package in a backed-up or disposable colony and check actual behavior, not just whether the menu opens. Cover the base game, active DLC panels, map and target scope, disabled states, save/reload and relevant UI sizes. When reporting results, record the game build, mod version, active DLCs and save mode. The [roadmap](ROADMAP.md) lists the existing headless and interactive checks. It also documents use of `-Headless -QuitAfterBoot` for boot checks; these do not replace interactive gameplay tests.

</details>

## Contributing & support

- Report reproducible problems or feature suggestions through [GitHub Issues](https://github.com/Leak1337/rimworld-trainer/issues) or the [Nexus Mods listing](https://www.nexusmods.com/rimworld/mods/907).
- Include the trainer version, exact RimWorld build, active DLCs, relevant installed mods, steps to reproduce, and any relevant game log excerpt. Remove personal data and avoid publishing save files that contain private information.
- Contributions should preserve save compatibility, explain their changes and state which tests actually ran. For development priorities, see [ROADMAP.md](ROADMAP.md).

## License & attribution

<a id="license-and-attribution"></a>

Original project: [Leak1337/rimworld-trainer](https://github.com/Leak1337/rimworld-trainer).

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.

Harmony is bundled with its own license (`About/Harmony-LICENSE.txt` in the installable package). Keep the included license and notice files when redistributing.
