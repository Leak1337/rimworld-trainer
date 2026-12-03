# RimWorld Trainer

**[Direct download – RimWorldTrainer.zip](https://github.com/Leak1337/rimworld-trainer/releases/download/v0.1.0-alpha.1/RimWorldTrainer.zip)** · [All releases](https://github.com/Leak1337/rimworld-trainer/releases)

Extract the ZIP into RimWorld's `Mods` folder, enable **RimWorld Trainer**, and restart the game.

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

The mod declares no external mod dependencies. Separate DLC combinations, RimWorld 1.6, and third-party mod packs are still awaiting playtesting. Special items that require extra game data, such as corpses and genepacks, are excluded from the spawn catalog.

## Upcoming alpha features

The trainer uses a category sidebar for **Items**, **Colonists**, **Research**, and **Construction**. Use **Find a function** to jump to a matching action. Hover over an action to read its explanation in English.

### Colonists

Open **Trainer → Colonists** and choose a free colonist on the current map. If one colonist was selected when you opened the trainer, the panel uses them as the starting target.

- **Heal injuries** removes temporary injuries. Scars, missing body parts, and illnesses remain.
- **Refill needs** tops up food, rest, recreation, and comfort.
- **Set level** changes a single enabled skill's base level from 0 to 20 and resets progress toward its next level. The panel shows the effective level separately so aptitude bonuses and penalties remain visible.

### Research and construction

- **Finish current project** completes the active regular research project once its usual requirements are met. Start a project in RimWorld's Research tab, then review and confirm it in the trainer.
- **Finish selected plans** completes the selected player-owned building blueprints and unfinished frames on the current map. The trainer previews eligible plans and the builder it will use. The site needs suitable terrain, a clear footprint, and an eligible colonist. The action skips remaining work and materials and uses up any materials already delivered.

## Build from source

Install the .NET 10 SDK and point the build at your RimWorld 1.7 installation directory.

```powershell
dotnet build .\src\RimWorldTrainer.csproj -c Release "-p:RimWorldDir=C:\Path\To\RimWorld"
```

Copy `artifacts/RimWorldTrainer` to the game's `Mods` directory. The build references game assemblies from your local installation.
