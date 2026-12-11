using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class WorldPanel
{
    private const float CardHeight = 108f;
    private const string NoMap = "Open a colony map to use this action.";
    private const string Unsupported = "Unavailable with this RimWorld build.";
    private static readonly string[] Titles = ["Raids", "Weather", "Temperature", "Time and season", "Traders",
        "Fires", "Faction relations", "Teleport", "Map fog", "Simulation speed"];
    private static readonly TrainerAction StartRaid = new("world-start-raid", "Start a raid",
        "Choose threat points and confirm a hostile raid on the active map.", "enemy threat points spawn");
    private static readonly TrainerAction BlockRaids = new("world-block-raids", "Block automatic raids",
        "Toggle automatic hostile raids for the current colony.", "raid prevention disable allow");
    private static readonly TrainerAction Weather = new(ActionIds.SetWeather, "Set weather",
        "Choose the weather on the active map.", "rain snow clear fog storm");
    private static readonly TrainerAction Temperature = new(ActionIds.SetTemperature, "Set temperature offset",
        "Change the active map's outdoor temperature offset. Zero clears it.", "heat cold celsius");
    private static readonly TrainerAction Hour = new("world-hour", "Set local hour",
        "Advance the world calendar to the chosen local hour.", "calendar time clock midnight");
    private static readonly TrainerAction ChangeSeason = new("world-season", "Set local season",
        "Advance the world calendar to the chosen season at this location.", "calendar spring summer fall autumn winter");
    private static readonly TrainerAction Caravan = new("world-caravan", "Trade caravan",
        "Confirm a trade caravan arrival on the active map.", "trader merchant ground");
    private static readonly TrainerAction Orbital = new("world-orbital-trader", "Orbital trader",
        "Confirm an orbital trader arrival on the active map.", "trade merchant ship");
    private static readonly TrainerAction Extinguish = new("world-extinguish", "Extinguish all fires",
        "Preview and extinguish fires on the active map.", "fire burning extinguish");
    private static readonly TrainerAction FactionRelations = new("world-faction-relations", "Change faction relations",
        "Set a faction's relationship with the colony.", "faction diplomacy goodwill neutral hostile ally");
    private static readonly TrainerAction Teleport = new("world-teleport", "Teleport colonist",
        "Move a chosen colonist to a visible, unoccupied cell on the active map.", "move pawn destination");
    private static readonly TrainerAction RevealMap = new("world-reveal-map", "Reveal current map",
        "Confirm removal of fog on the active map.", "fog visibility uncover reveal");
    private static readonly TrainerAction Speed = new("world-speed", "Set simulation speed",
        "Choose a multiplier for the current game speed.", "time fast ticks multiplier");

    internal static IReadOnlyList<TrainerAction> Actions { get; } =
        [StartRaid, BlockRaids, Weather, Temperature, Hour, ChangeSeason, Caravan, Orbital, Extinguish, FactionRelations, Teleport, RevealMap, Speed];
    private Pawn? pawn;

    private static int Columns(float width) => TrainerUi.GridColumns(width, 276f);
    internal static float Height(float width) => TrainerUi.GridHeight(Titles.Length, Columns(width), CardHeight);

    internal void Draw(Rect panel, ActionControls controls, Action<Map, Pawn> teleport)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        Map? map = TrainerUi.CurrentMap;
        bool mapped = map is { Disposed: false };
        string? mapBlock = mapped ? null : NoMap;
        int columns = Columns(panel.width);
        for (int i = 0; i < Titles.Length; i++)
        {
            Rect box = TrainerUi.GridCell(panel, i, columns, CardHeight);
            TrainerUi.DrawCard(box);
            Rect body = box.ContractedBy(TrainerUi.Padding);
            TrainerUi.GroupHeading(new Rect(body.x, body.y, body.width, 24f), Titles[i]);
        }

        var (startRaid, blockRaids) = Buttons(0);
        At(0, StartRaid, startRaid, mapBlock, () =>
        {
            Map target = map!;
            int current = Math.Clamp((int)StorytellerUtility.DefaultThreatPointsNow(target), 35, 10000);
            Number("Raid threat points", current, 35, 10000, points =>
                WorldControl.ConfirmMap(target, $"Start a hostile raid worth {points:N0} threat points?",
                    () => WorldControl.FireIncident(target, IncidentDefOf.RaidEnemy, points)));
        }, "Start a raid…");
        At(0, BlockRaids, blockRaids, WorldControl.RaidSwitchAvailable ? null : Unsupported, () =>
        {
            session.BlockRaids = !session.BlockRaids;
            WorldControl.Report(session.BlockRaids ? "Blocked automatic hostile raid incidents." : "Allowed automatic hostile raid incidents.");
        }, session.BlockRaids ? "Raids blocked" : "Raids allowed");

        One(1, Weather, mapBlock, () =>
        {
            Map target = map!;
            var choices = DefDatabase<WeatherDef>.AllDefsListForReading.OrderBy(def => def.label).Select(def =>
                new TrainerMenuOption(def.LabelCap, () =>
                {
                    if (TrainerUi.CurrentMap != target) return;
                    target.weatherManager.TransitionTo(def);
                    WorldControl.Report($"Weather changing to {def.LabelCap}.");
                })).ToList();
            TrainerUi.OpenMenu(choices);
        }, $"{map?.weatherManager.CurWeatherPerceived?.LabelCap ?? "Choose weather"}  ▾");

        float offset = mapped ? TrainerTemperatureCondition.Active(map!)?.TemperatureOffset() ?? 0f : 0f;
        One(2, Temperature, mapBlock, () =>
            {
                Map target = map!;
                Number("Outdoor temperature offset (°C, 0 clears)", (int)offset, -100, 100, result =>
                {
                    if (TrainerUi.CurrentMap == target) TrainerTemperatureCondition.Set(target, result);
                });
            }, mapped ? $"{map!.mapTemperature.OutdoorTemp:N1} °C · Offset {offset:+0;-0;0}  ▾" : "Set temperature offset…");

        string? calendarBlock = mapBlock ?? (map!.Tile.Valid ? null : "The active map has no local calendar.");
        bool calendar = calendarBlock is null;
        var (hourButton, seasonButton) = Buttons(3);
        At(3, Hour, hourButton, calendarBlock, () =>
        {
            Map target = map!;
            Number("Local hour (24-hour clock)", GenLocalDate.HourOfDay(target), 0, 23,
                hour => WorldControl.ConfirmMap(target, $"Advance the world calendar to {hour:00}:00?",
                    () => WorldControl.SetHour(target, hour)));
        }, calendar ? $"{GenLocalDate.HourOfDay(map!):00}:00  ▾" : "Set hour…");
        At(3, ChangeSeason, seasonButton, calendarBlock, () =>
        {
            Map target = map!;
            TrainerUi.OpenMenu(new[] { Season.Spring, Season.Summer, Season.Fall, Season.Winter }.Select(season =>
                new TrainerMenuOption(season.LabelCap(), () => WorldControl.ConfirmMap(target,
                    $"Advance the world calendar to the next local {season.LabelCap()}?",
                    () => WorldControl.SetSeason(target, season)))).ToList());
        }, calendar ? $"{GenLocalDate.Season(map!).LabelCap()}  ▾" : "Set season…");

        var (caravan, orbital) = Buttons(4);
        At(4, Caravan, caravan, mapBlock, () => Trader(map!, IncidentDefOf.TraderCaravanArrival));
        At(4, Orbital, orbital, mapBlock, () => Trader(map!, IncidentDefOf.OrbitalTraderArrival));

        string? fireBlock = mapBlock ?? (map!.listerThings.ThingsInGroup(ThingRequestGroup.Fire).Count == 0
            ? "There are no fires on this map." : null);
        One(5, Extinguish, fireBlock, () =>
        {
            Map target = map!;
            Thing[] fires = target.listerThings.ThingsInGroup(ThingRequestGroup.Fire).ToArray();
            if (fires.Length == 0)
            {
                WorldControl.Report("There are no fires on this map.", false);
                return;
            }
            WorldControl.ConfirmMap(target, $"Extinguish {fires.Length} fires on this map?", () =>
            {
                int count = 0;
                foreach (Thing fire in fires)
                {
                    if (!fire.Spawned || fire.Map != target) continue;
                    fire.Destroy(DestroyMode.Vanish);
                    count++;
                }
                WorldControl.Report($"Extinguished {count} fires.", count > 0);
            });
        });

        One(6, FactionRelations, null, OpenFactions, "Choose faction…");

        if (pawn is not null && (map is null || !ColonistActions.IsAvailable(pawn, map))) pawn = null;
        Pawn? targetPawn = pawn ?? (map is null ? null : TrainerUi.SelectedColonist(map));
        if (mapped && map is { } current)
        {
            var (first, last) = Buttons(7);
            TrainerUi.DrawColonistPicker(first, current, targetPawn, selected => pawn = selected);
            At(7, Teleport, last, targetPawn is null ? "Choose a colonist on this map." : null, () =>
            {
                if (targetPawn is { } selected) teleport(current, selected);
            }, "Choose destination");
        }
        else One(7, Teleport, NoMap, () => { }, "Choose destination");

        One(8, RevealMap, mapBlock, () =>
        {
            Map target = map!;
            WorldControl.ConfirmMap(target, "Reveal every fogged cell on this map? The revealed areas stay visible.", () =>
            {
                target.fogGrid.ClearAllFog();
                WorldControl.Report("Revealed the current map.");
            });
        });

        One(9, Speed, WorldControl.SpeedAvailable ? null : Unsupported, () =>
            TrainerUi.OpenMenu(new[] { 1, 2, 3, 5 }.Select(speed => new TrainerMenuOption($"{speed}× current game speed", () =>
            {
                session.WorldSpeed = speed;
                WorldControl.Report($"Set simulation multiplier to {speed}×.");
            })).ToList()), $"{session.WorldSpeed}× current game speed  ▾");

        void One(int index, TrainerAction action, string? blocked, Action apply, string? label = null)
        {
            Rect body = Body(index);
            Rect rect = new(body.x, body.yMax - TrainerUi.ControlHeight, body.width, TrainerUi.ControlHeight);
            At(index, action, rect, blocked, apply, label);
        }

        void At(int index, TrainerAction action, Rect rect, string? blocked, Action apply, string? label = null)
        {
            if (blocked is not null && controls.IsSelected(action.Id))
            {
                Rect body = Body(index);
                TrainerUi.StatusLine(new Rect(body.x, rect.y - 24f, body.width, 20f), blocked, warning: true, font: GameFont.Tiny);
            }
            if (controls.Button(action.Id, rect, label ?? action.Name, blocked ?? action.Help, enabled: blocked is null)) apply();
        }

        Rect Body(int index) => TrainerUi.GridCell(panel, index, columns, CardHeight).ContractedBy(TrainerUi.Padding);

        (Rect, Rect) Buttons(int index)
        {
            Rect body = Body(index);
            float half = (body.width - 8f) / 2f;
            float y = body.yMax - TrainerUi.ControlHeight;
            return (new Rect(body.x, y, half, TrainerUi.ControlHeight),
                new Rect(body.xMax - half, y, half, TrainerUi.ControlHeight));
        }
    }

    private static void OpenFactions()
    {
        List<TrainerMenuOption> entries = Find.FactionManager.AllFactionsVisible
            .Where(faction => !faction.IsPlayer && !faction.defeated && !faction.def.permanentEnemy)
            .OrderBy(faction => faction.Name)
            .Select(faction => new TrainerMenuOption($"{faction.Name} · {faction.PlayerRelationKind}", () => EditFaction(faction))).ToList();
        TrainerUi.OpenMenu(entries);
    }

    private static void EditFaction(Faction faction)
    {
        Game? game = Current.Game;
        TrainerUi.OpenMenu(Enum.GetValues<FactionRelationKind>().Select(kind =>
            new TrainerMenuOption(kind.ToString(), kind == faction.PlayerRelationKind ? null : () =>
                TrainerUi.ConfirmChange($"Set the relationship with {faction.Name} to {kind}?", () =>
                {
                    if (Current.Game != game || faction.defeated) return;
                    Faction player = Faction.OfPlayer;
                    if (faction.HasGoodwill && player.HasGoodwill)
                    {
                        int wanted = kind == FactionRelationKind.Ally ? 100 : kind == FactionRelationKind.Hostile ? -100 : 0;
                        int situational = faction.PlayerGoodwill - faction.BaseGoodwillWith(player);
                        int goodwill = Math.Clamp(wanted - situational, -100, 100);
                        faction.RelationWith(player).baseGoodwill = goodwill;
                        player.RelationWith(faction).baseGoodwill = goodwill;
                        faction.Notify_GoodwillSituationsChanged(player, canSendHostilityLetter: true, reason: null, lookTarget: null);
                    }
                    else faction.SetRelationDirect(player, kind, canSendHostilityLetter: true, reason: null);
                    bool changed = faction.PlayerRelationKind == kind;
                    WorldControl.Report(changed ? $"{faction.Name} is now {kind}." : "This relationship could not be changed.", changed);
                }))).ToList());
    }

    private static void Trader(Map map, IncidentDef incident) =>
        WorldControl.ConfirmMap(map, $"Start {incident.LabelCap} on this map?", () => WorldControl.FireIncident(map, incident));

    private static void Number(string name, int current, int min, int max, Action<int> save) =>
        Find.WindowStack.Add(new DashboardNumberDialog(name, current, min, max, save));
}
