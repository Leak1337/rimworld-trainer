using System.Diagnostics;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class DashboardSnapshot
{
    public required Map Map { get; init; }
    public required Pawn[] Colonists { get; init; }
    public required Pawn[] Hostiles { get; init; }
    public required Dictionary<ThingDef, int> Resources { get; init; }
    public required IReadOnlyDictionary<string, string[]> Metrics { get; init; }
    public required (string Label, float Level)[] Needs { get; init; }
    public float? ResearchProgress { get; init; }
    public float FoodDays { get; init; }
    public float Health { get; init; }
    public float PowerBalance { get; init; }
    public int HungryAnimals { get; init; }
    public int Injured { get; init; }
    public int Damaged { get; init; }
    public int Unfinished { get; init; }

    public static DashboardSnapshot Read(Map map)
    {
        Pawn[] colonists = map.mapPawns.FreeColonists.OrderBy(pawn => pawn.LabelShort).ToArray();
        Pawn[] animals = map.mapPawns.ColonyAnimals.ToArray();
        int injured = colonists.Count(HasInjury);
        int hungryAnimals = animals.Count(pawn => pawn.needs?.food is { } food &&
            food.CurLevelPercentage <= food.PercentageThreshHungry);
        int sickAnimals = animals.Count(pawn => pawn.health.hediffSet.hediffs.Any(hediff => hediff.Visible &&
            (hediff.def.isInfection || hediff is HediffWithComps condition &&
                condition.GetComp<HediffComp_Immunizable>() is { FullyImmune: false })));
        float health = AverageHealth(colonists);
        (string Label, float Level)[] needs =
        [
            ("Fullness", Mean(colonists, pawn => pawn.needs?.food?.CurLevelPercentage)),
            ("Rest", Mean(colonists, pawn => pawn.needs?.rest?.CurLevelPercentage)),
            ("Recreation", Mean(colonists, pawn => pawn.needs?.joy?.CurLevelPercentage)),
            ("Mood", Mean(colonists, pawn => pawn.needs?.mood?.CurLevelPercentage))
        ];

        Building[] buildings = map.listerBuildings.AllBuildingsColonistOfClass<Building>().ToArray();
        int damaged = buildings.Count(building => building is not Frame && building.def.useHitPoints &&
            building.HitPoints < building.MaxHitPoints);
        int unfinished = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint)
            .Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
            .Count(plan => plan.Faction == Faction.OfPlayer);
        Bill[] bills = buildings.OfType<IBillGiver>().SelectMany(table => table.BillStack.Bills)
            .Where(bill => !bill.suspended && !bill.DeletedOrDereferenced && bill.ShouldDoNow()).ToArray();

        var resources = map.resourceCounter.AllCountedAmounts.Where(resource => resource.Value > 0)
            .ToDictionary(resource => resource.Key, resource => resource.Value);
        var (nutrition, nutritionPerDay, foodDays) = ReadFood(map, colonists);

        var power = map.powerNetManager.AllNetsListForReading.SelectMany(net => net.powerComps)
            .Where(trader => trader.PowerOn).ToArray();
        float generation = power.Sum(trader => Math.Max(0f, trader.PowerOutput));
        float demand = -power.Sum(trader => Math.Min(0f, trader.PowerOutput));
        var batteries = buildings.Select(building => building.GetComp<CompPowerBattery>()).OfType<CompPowerBattery>().ToArray();
        Pawn[] hostiles = VisibleHostiles(map).ToArray();
        ResearchProjectDef? research = Find.ResearchManager.GetProject();
        var weather = map.weatherManager.CurWeatherPerceived;
        var wealth = map.wealthWatcher;

        return new DashboardSnapshot
        {
            Map = map, Colonists = colonists, Hostiles = hostiles, Resources = resources,
            Needs = needs, ResearchProgress = research?.ProgressPercent,
            FoodDays = foodDays, Health = health, PowerBalance = generation - demand,
            HungryAnimals = hungryAnimals, Injured = injured, Damaged = damaged, Unfinished = unfinished,
            Metrics = new Dictionary<string, string[]>
            {
                ["population"] = [$"{colonists.Length} free colonists  ·  {injured} injured",
                    $"{map.mapPawns.PrisonersOfColonyCount} prisoners on this map", $"{Find.StoryWatcher.statsRecord.colonistsKilled} deaths in this colony's history"],
                ["animals"] = [$"{animals.Length} colony animals", $"{hungryAnimals} hungry  ·  {sickAnimals} with detectable disease"],
                ["health"] = [$"{Percent(health)} average colonist health", $"{colonists.Count(pawn => pawn.Downed)} downed"],
                ["needs"] = needs.Select(need => $"{need.Label}  {Percent(need.Level)}").ToArray(),
                ["resources"] = [$"{resources.Values.Sum(count => (long)count):N0} counted units", $"{resources.Count} resource types"],
                ["food"] = [$"{nutrition:N1} edible nutrition", float.IsNaN(foodDays) ? "No food demand to estimate." : $"{foodDays:N1} days  ·  {nutritionPerDay:N1} nutrition/day"],
                ["power"] = [$"{generation:N0} W production  ·  {demand:N0} W use",
                    $"{batteries.Sum(battery => battery.StoredEnergy):N0} / {batteries.Sum(battery => battery.Props.storedEnergyMax):N0} Wd stored"],
                ["security"] = [$"{hostiles.Length} visible active hostiles", $"{buildings.OfType<Building_Trap>().Count()} traps  ·  {buildings.OfType<Building_Turret>().Count()} turrets"],
                ["research"] = research is null ? ["No current project."] : [$"{research.LabelCap}", $"{research.ProgressPercent:P0} complete"],
                ["buildings"] = [$"{damaged} damaged", $"{unfinished} unfinished plans and frames"],
                ["production"] = [$"{bills.Length} active production bills", ..bills.GroupBy(bill => bill.recipe)
                    .OrderByDescending(group => group.Count()).Take(4).Select(group => $"{group.Key.LabelCap}  × {group.Count()}")],
                ["weather"] = [$"{map.mapTemperature.OutdoorTemp:N1} °C  ·  {weather?.LabelCap}", $"{GenLocalDate.Season(map).LabelCap()}"],
                ["storyteller"] = [$"{Find.Storyteller.def.LabelCap}", $"{Find.Storyteller.difficultyDef?.LabelCap ?? "Custom"} difficulty"],
                ["wealth"] = [$"{wealth.WealthTotal:N0} total", $"{wealth.WealthBuildings:N0} buildings  ·  {wealth.WealthItems:N0} items", $"{wealth.WealthPawns:N0} pawns (including animals)"]
            }
        };
    }

    public static bool HasInjury(Pawn pawn) => pawn.health.hediffSet.hediffs.Any(hediff => hediff is Hediff_Injury);

    public static IEnumerable<Pawn> VisibleHostiles(Map map) =>
        map.attackTargetsCache.TargetsHostileToColony.Select(target => target.Thing).OfType<Pawn>()
            .Where(pawn => pawn.Spawned && !pawn.DeadOrDowned && !pawn.Position.Fogged(map));

    public static float AverageHealth(IEnumerable<Pawn> colonists) =>
        Mean(colonists, pawn => pawn.health.summaryHealth.SummaryHealthPercent);

    public static (float Stock, float DailyUse, float Days) ReadFood(Map map, IEnumerable<Pawn> colonists)
    {
        float stock = map.resourceCounter.TotalHumanEdibleNutrition;
        float dailyUse = colonists.Concat(map.mapPawns.PrisonersOfColony).Concat(map.mapPawns.SlavesOfColonySpawned)
            .Distinct().Sum(pawn => pawn.needs?.food?.FoodFallPerTick ?? 0f) * GenDate.TicksPerDay;
        return (stock, dailyUse, dailyUse > 0f ? stock / dailyUse : float.NaN);
    }

    private static float Mean(IEnumerable<Pawn> pawns, Func<Pawn, float?> get) =>
        pawns.Select(get).Where(value => value.HasValue).Select(value => value!.Value)
            .DefaultIfEmpty(float.NaN).Average();

    private static string Percent(float value) => float.IsNaN(value) ? "—" : value.ToString("P0");
}

internal sealed class DashboardPerformance
{
    private readonly Process process = Process.GetCurrentProcess();
    private double lastTime = -1;
    private int lastTick;
    private int lastFrame;
    private TimeSpan lastCpu;
    private string rates = "Sampling FPS and TPS…";
    private string usage = "Sampling process usage…";
    public string[] Rows { get; private set; } = [];

    public void Read(double now)
    {
        int ticks = Find.TickManager.TicksGame;
        int frames = Time.frameCount;
        process.Refresh();
        TimeSpan cpu = process.TotalProcessorTime;
        double elapsed = now - lastTime;
        if (lastTime >= 0 && elapsed > 0 && ticks >= lastTick)
        {
            rates = $"{(frames - lastFrame) / elapsed:N0} FPS  ·  {(ticks - lastTick) / elapsed:N0} TPS";
            double load = (cpu - lastCpu).TotalSeconds / elapsed / Environment.ProcessorCount;
            usage = $"{load:P1} CPU (game process)";
        }

        Rows = [rates, $"{process.WorkingSet64 / (1024d * 1024d):N0} MiB RAM  ·  {usage}",
            Find.TickManager.Paused ? "Game paused" : $"Speed  {Find.TickManager.CurTimeSpeed}"];
        (lastTime, lastTick, lastFrame, lastCpu) = (now, ticks, frames, cpu);
    }

    public void Dispose() => process.Dispose();

    public void ResetSample()
    {
        lastTime = -1;
        rates = "Sampling FPS and TPS…";
        usage = "Sampling process usage…";
    }
}
