# RimWorld Trainer

**[Direct download – RimWorldTrainer.zip](https://github.com/Leak1337/rimworld-trainer/releases/download/v0.1.0-alpha.1/RimWorldTrainer.zip)** · [All releases](https://github.com/Leak1337/rimworld-trainer/releases)

Extract the ZIP into RimWorld's `Mods` folder, enable **RimWorld Trainer**, and restart the game.

The direct download contains Alpha 1. The source in this repository is Trainer 1.0.

An in-game trainer for single-player **RimWorld 1.7 (Waylith)** on Windows. Load a colony and click **Trainer** in the bottom bar. The game pauses while the menu is open.

| Feature | What it does |
| --- | --- |
| Item search | Find haulable items by their display name or internal ID. The catalog reads the game's loaded item definitions. |
| Quantity and material | Enter a quantity and choose a compatible material for items made from stuff. |
| Map placement | Click **Choose map cell**, then select a cell on the colony map. RimWorld places the items on or near the cell and reports how many fit. |
| Game and DLC status | See the running RimWorld build and which official expansions are active. |

## Install or update

1. Close RimWorld and extract `RimWorldTrainer.zip` into the `Mods` folder next to `RimWorld.exe`. The resulting path should be `Mods/RimWorldTrainer/About/About.xml`. For an update, replace the existing `RimWorldTrainer` folder.
2. Start the game, enable **RimWorld Trainer** in the main menu under **Mods**, and restart if prompted.
3. Load a colony and click **Trainer** in the bottom bar. Press **Esc** or right-click to cancel map targeting.

## Compatibility

The first alpha was tested on **RimWorld 1.7.5021 rev1365** with **Royalty, Ideology, Biotech, Anomaly, and Odyssey** active together. The test covered item search, custom material selection, multiple-item placement, and saving and reloading a colony after an item spawn.

Trainer 1.0 targets the RimWorld 1.7.5021 rev1365 game assemblies. The mod declares no external mod dependencies. The item catalog excludes special items that require extra game data, such as corpses and genepacks.

## Features in Trainer 1.0 source

The trainer opens on **Colony** and shows the active map, the number of free colonists on it, and the current selection count. The sidebar groups shortcuts under **Quick access**, base-game actions under **Colony tools**, and active expansion panels under **DLC tools**. Use **Find a function** to jump to a matching action, or press **Enter** in the search field to open the first available result.

Press **Pause** to open the trainer. Change this shortcut in RimWorld's keyboard configuration under **Main tabs → Toggle trainer tab**. **All functions** lists trainer actions and names the expansion needed for locked tools. Select **Pin** next to an available action to keep a shortcut in **Favorites** across play sessions. Search results and favorites highlight the matching control or the prerequisite that needs attention.

Hover over an action to see its scope and side effects in English. Use **Tooltips on/off** in the upper-right corner to hide or show trainer help. The setting is remembered when you reopen the trainer or restart the game.

### Colony

- **Repair selected buildings** restores the hit points of selected, player-owned buildings. Mechanical breakdowns still require repair.
- **Recharge batteries** fills player-owned batteries on the current map, including disconnected batteries.
- **Clean Home area** clears filth inside the Home area. Items and filth outside the area stay in place.

### Checkpoints

Open **Trainer → Checkpoints → Save checkpoint** and confirm the filename to create a separate timestamped save. To restore it, select **Load game** in RimWorld and choose the matching **Trainer checkpoint** entry. Checkpoints require a colony that allows manual saves.

The trainer previews the item, material, and quantity before map placement. After placement or cancellation, it returns to **Items** with the selection intact and shows how many items were placed. Skill changes, research completion, construction, title progress, bandwidth bonuses, and gene edits show the selected target and effect before confirmation.

### Colonists

Open **Trainer → Colonists** and choose a free colonist on the current map. If one colonist was selected when you opened the trainer, the panel uses them as the starting target.

- **Heal injuries** removes temporary injuries. Scars, missing body parts, and illnesses remain.
- **Refill needs** tops up food, rest, recreation, and comfort.
- **Set level** changes a single enabled skill's base level from 0 to 20 and resets progress toward its next level. The panel shows the effective level separately so aptitude bonuses and penalties remain visible.
- **Set skill passion** changes the selected enabled skill to no, minor, or major passion while preserving its level and XP.

### Research and construction

- **Finish current project** completes the active regular research project once its usual requirements are met. Start a project in RimWorld's Research tab, then review and confirm it in the trainer.
- **Finish selected plans** completes the selected player-owned building blueprints and unfinished frames on the current map. The trainer previews eligible plans and the builder it will use. The site needs suitable terrain, a clear footprint, and an eligible colonist. The action skips remaining work and materials and uses up any materials already delivered.

### DLC tools

- **Royalty** adds 5 Empire honor to a chosen colonist and applies the game's usual title rules. It can also refill psyfocus for a colonist with a psylink.
- **Ideology** restores a chosen colonist's certainty in their current ideoligion. **Fill development points** prepares the colony's primary fluid ideoligion for its next reform, which you start in the game's Ideology tab.
- **Biotech** adds a one-time +20 bandwidth bonus to a colonist who has a mechlink. The gene editor adds or removes supported Biotech xenogenes one at a time, with a confirmation. It checks for conflicts and dependencies and preserves inherited genes.
- **Anomaly** completes the active basic or advanced project by adding its remaining entity knowledge. Start the project in the Anomaly research tab after meeting its requirements.
- **Odyssey** fills connected, functioning gravship fuel tanks and reports launch readiness at the pilot console. Choose the pilot and destination using the normal launch flow.

## Build from source

Install the .NET 10 SDK and point the build at your RimWorld 1.7 installation directory.

```powershell
dotnet build .\src\RimWorldTrainer.csproj -c Release "-p:RimWorldDir=C:\Path\To\RimWorld"
```

Copy `artifacts/RimWorldTrainer` to the game's `Mods` directory. The build references game assemblies from your local installation.
