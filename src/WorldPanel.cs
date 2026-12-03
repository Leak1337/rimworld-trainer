using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class WorldPanel
{
    private const float CardHeight = 88f;
    private static readonly string[] Titles = ["Raids", "Weather", "Temperature", "Time and season", "Traders",
        "Fires", "Faction relations", "Teleport", "Map fog", "Simulation speed"];
    private Pawn? pawn;

    private static int Columns(float width) => TrainerUi.GridColumns(width, 276f);
    internal static float Height(float width) => TrainerUi.GridHeight(Titles.Length, Columns(width), CardHeight);

    internal void Draw(Rect panel, Action<Map, Pawn> teleport)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        Map? map = TrainerUi.CurrentMap;
        bool mapped = map is { Disposed: false };
        int columns = Columns(panel.width);
        for (int i = 0; i < Titles.Length; i++)
        {
            Rect box = TrainerUi.GridCell(panel, i, columns, CardHeight);
            TrainerUi.DrawCard(box);
            Rect body = box.ContractedBy(TrainerUi.Padding);
            TrainerUi.TextAt(new Rect(body.x, body.y, body.width, 24f), Titles[i], TrainerUi.Ink);
        }

        Pair(0, "Start a raid…", mapped, () =>
        {
            Map target = map!;
            int current = Math.Clamp((int)StorytellerUtility.DefaultThreatPointsNow(target), 35, 10000);
            Number("Raid threat points", current, 35, 10000, points =>
                WorldControl.ConfirmMap(target, $"Start a hostile raid worth {points:N0} threat points?",
                    () => WorldControl.FireIncident(target, IncidentDefOf.RaidEnemy, points)));
        }, session.BlockRaids ? "Raids blocked" : "Raids allowed", WorldControl.RaidSwitchAvailable, () =>
        {
            session.BlockRaids = !session.BlockRaids;
            WorldControl.Report(session.BlockRaids ? "Blocked automatic hostile raid incidents." : "Allowed automatic hostile raid incidents.");
        });

        One(1, $"{map?.weatherManager.CurWeatherPerceived?.LabelCap ?? "Choose weather"}  ▾", mapped, () =>
        {
            Map target = map!;
            var choices = DefDatabase<WeatherDef>.AllDefsListForReading.OrderBy(def => def.label).Select(def =>
                new FloatMenuOption(def.LabelCap, () =>
                {
                    if (TrainerUi.CurrentMap != target) return;
                    target.weatherManager.TransitionTo(def);
                    WorldControl.Report($"Weather changing to {def.LabelCap}.");
                })).ToList();
            Menu(choices);
        });

        float offset = mapped ? TrainerTemperatureCondition.Active(map!)?.TemperatureOffset() ?? 0f : 0f;
        One(2, mapped ? $"{map!.mapTemperature.OutdoorTemp:N1} °C · Offset {offset:+0;-0;0}  ▾" : "Set temperature offset…",
            mapped, () =>
            {
                Map target = map!;
                Number("Outdoor temperature offset (°C, 0 clears)", (int)offset, -100, 100, result =>
                {
                    if (TrainerUi.CurrentMap == target) TrainerTemperatureCondition.Set(target, result);
                });
            });

        bool calendar = mapped && map!.Tile.Valid;
        Pair(3, calendar ? $"{GenLocalDate.HourOfDay(map!):00}:00  ▾" : "Set hour…", calendar, () =>
        {
            Map target = map!;
            Number("Local hour (24-hour clock)", GenLocalDate.HourOfDay(target), 0, 23,
                hour => WorldControl.ConfirmMap(target, $"Advance the world calendar to {hour:00}:00?",
                    () => WorldControl.SetHour(target, hour)));
        }, calendar ? $"{GenLocalDate.Season(map!).LabelCap()}  ▾" : "Set season…", calendar, () =>
        {
            Map target = map!;
            Menu(new[] { Season.Spring, Season.Summer, Season.Fall, Season.Winter }.Select(season =>
                new FloatMenuOption(season.LabelCap(), () => WorldControl.ConfirmMap(target,
                    $"Advance the world calendar to the next local {season.LabelCap()}?",
                    () => WorldControl.SetSeason(target, season)))).ToList());
        });

        Pair(4, "Trade caravan", mapped, () => Trader(map!, IncidentDefOf.TraderCaravanArrival),
            "Orbital trader", mapped, () => Trader(map!, IncidentDefOf.OrbitalTraderArrival));

        One(5, "Extinguish all fires", mapped, () =>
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

        One(6, "Choose faction…", true, OpenFactions);

        if (pawn is not null && (map is null || !ColonistActions.IsAvailable(pawn, map))) pawn = null;
        Pawn? targetPawn = pawn ?? (map is null ? null : TrainerUi.SelectedColonist(map));
        if (map is { } current)
        {
            var (first, last) = Buttons(7);
            TrainerUi.DrawColonistPicker(first, current, targetPawn, selected => pawn = selected);
            if (TrainerUi.Button(last, "Choose destination", targetPawn is not null) && targetPawn is { } selected)
                teleport(current, selected);
        }
        else One(7, "Open a colony map", false, () => { });

        One(8, "Reveal current map", mapped, () =>
        {
            Map target = map!;
            WorldControl.ConfirmMap(target, "Reveal every fogged cell on this map? The revealed areas stay visible.", () =>
            {
                target.fogGrid.ClearAllFog();
                WorldControl.Report("Revealed the current map.");
            });
        });

        One(9, $"{session.WorldSpeed}× current game speed  ▾", WorldControl.SpeedAvailable, () =>
            Menu(new[] { 1, 2, 3, 5 }.Select(speed => new FloatMenuOption($"{speed}× current game speed", () =>
            {
                session.WorldSpeed = speed;
                WorldControl.Report($"Set simulation multiplier to {speed}×.");
            })).ToList()));

        void One(int index, string label, bool active, Action apply)
        {
            Rect body = TrainerUi.GridCell(panel, index, columns, CardHeight).ContractedBy(TrainerUi.Padding);
            Rect rect = new(body.x, body.yMax - TrainerUi.ControlHeight, body.width, TrainerUi.ControlHeight);
            TrainerUi.RegisterTooltip(rect, label);
            if (TrainerUi.Button(rect, label, active)) apply();
        }

        void Pair(int index, string first, bool firstActive, Action firstAction, string second, bool secondActive, Action secondAction)
        {
            var (left, right) = Buttons(index);
            TrainerUi.RegisterTooltip(left, first);
            TrainerUi.RegisterTooltip(right, second);
            if (TrainerUi.Button(left, first, firstActive)) firstAction();
            if (TrainerUi.Button(right, second, secondActive)) secondAction();
        }

        (Rect, Rect) Buttons(int index)
        {
            Rect body = TrainerUi.GridCell(panel, index, columns, CardHeight).ContractedBy(TrainerUi.Padding);
            float half = (body.width - 8f) / 2f;
            float y = body.yMax - TrainerUi.ControlHeight;
            return (new Rect(body.x, y, half, TrainerUi.ControlHeight),
                new Rect(body.xMax - half, y, half, TrainerUi.ControlHeight));
        }
    }

    private static void OpenFactions()
    {
        List<FloatMenuOption> entries = Find.FactionManager.AllFactionsVisible
            .Where(faction => !faction.IsPlayer && !faction.defeated && !faction.def.permanentEnemy)
            .OrderBy(faction => faction.Name)
            .Select(faction => new FloatMenuOption($"{faction.Name} · {faction.PlayerRelationKind}", () => EditFaction(faction))).ToList();
        Menu(entries);
    }

    private static void EditFaction(Faction faction)
    {
        Game? game = Current.Game;
        Menu(Enum.GetValues<FactionRelationKind>().Select(kind =>
            new FloatMenuOption(kind.ToString(), kind == faction.PlayerRelationKind ? null : () =>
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

    private static void Menu(List<FloatMenuOption> options)
    {
        if (options.Count == 0) options.Add(new FloatMenuOption("No available choices", null));
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
