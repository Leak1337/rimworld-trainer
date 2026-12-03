using System.Diagnostics;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal enum CheatProfile { Off, ColonistCare, BatteryReserve, ColonySupport }

public sealed class DashboardSession(Game game) : GameComponent
{
    private readonly Stopwatch timer = Stopwatch.StartNew();
    private readonly List<DashboardAction> actions = [];
    private readonly List<string> notifications = [];
    private readonly Dictionary<int, Dictionary<string, string>> alerts = [];
    internal CheatProfile Profile;
    internal BasicCheats BasicRules;
    internal CombatRules CombatRules;
    internal bool BlockRaids;
    internal int WorldSpeed = 1;
    internal int AutomaticRuns { get; private set; }
    internal int ActionCount { get; private set; }
    internal int LastRunTick { get; private set; } = -1;
    internal TimeSpan Elapsed => timer.Elapsed;
    internal string Clock => $"{(int)Elapsed.TotalHours:00}:{Elapsed.Minutes:00}:{Elapsed.Seconds:00}";
    internal IReadOnlyList<DashboardAction> Actions => actions;
    internal IReadOnlyList<string> Notifications => notifications;
    internal static DashboardSession? CurrentSession => Current.Game?.GetComponent<DashboardSession>();
    internal bool CareEnabled => Profile is CheatProfile.ColonistCare or CheatProfile.ColonySupport;
    internal bool PowerEnabled => Profile is CheatProfile.BatteryReserve or CheatProfile.ColonySupport;
    internal bool Enabled(BasicCheats rule) => (BasicRules & rule) != 0 && BasicCheatHooks.Supports(rule);

    public override void StartedNewGame() => timer.Restart();
    public override void LoadedGame() => timer.Restart();

    public override void GameComponentTick()
    {
        int tick = Find.TickManager.TicksGame;
        if (BasicRules != BasicCheats.None) BasicCheatRules.Tick(game, this, tick);
        if (tick % 500 == 0)
        {
            foreach (Map map in game.PlayerHomeMaps) ReadAlerts(map);
        }

        if (Profile == CheatProfile.Off || tick % 2500 != 0) return;
        LastRunTick = tick;
        int colonists = 0;
        int batteries = 0;
        foreach (Map map in game.PlayerHomeMaps)
        {
            if (CareEnabled)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    if (pawn.needs?.food?.CurLevelPercentage <= 0.25f || pawn.needs?.rest?.CurLevelPercentage <= 0.25f)
                    {
                        if (ColonistActions.ApplyNeeds(pawn) > 0) colonists++;
                    }
                }
            }

            if (PowerEnabled)
                batteries += ColonyPanel.ChargeTargets(map)
                    .Count(battery => battery.StoredEnergyPct <= 0.25f && ColonyPanel.Charge(battery, map));
        }

        if (colonists == 0 && batteries == 0) return;
        AutomaticRuns++;
        Record($"Automatic care for {colonists} colonists  ·  {batteries} batteries charged");
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref Profile, "trainerProfile", CheatProfile.Off);
        Scribe_Values.Look(ref BasicRules, "trainerBasicRules", BasicCheats.None);
        Scribe_Values.Look(ref CombatRules, "trainerCombatRules", CombatRules.None);
        Scribe_Values.Look(ref BlockRaids, "trainerBlockRaids");
        Scribe_Values.Look(ref WorldSpeed, "trainerWorldSpeed", 1);
        WorldSpeed = Math.Clamp(WorldSpeed, 1, 5);
    }

    internal static void Record(string title, Func<bool>? undo = null)
    {
        if (CurrentSession is not { } session) return;
        session.ActionCount++;
        session.actions.Insert(0, new DashboardAction(title, undo));
        if (session.actions.Count > 40) session.actions.RemoveAt(40);
        session.Notify(title);
    }

    internal string[] ActiveAlerts(Map map) => alerts.TryGetValue(map.uniqueID, out var mapAlerts)
        ? mapAlerts.Values.ToArray() : [];

    internal void ReadAlerts(Map map)
    {
        if (TrainerMod.Instance is not { } mod) return;
        DashboardTile settings = mod.Dashboard.Tiles.Find(tile => tile.Id == "alerts") ?? new DashboardTile();
        var previous = alerts.GetValueOrDefault(map.uniqueID);
        var active = new Dictionary<string, string>(StringComparer.Ordinal);
        var colonists = map.mapPawns.FreeColonists;
        if (settings.AlertFoodDays > 0 && DashboardSnapshot.ReadFood(map, colonists).Days < settings.AlertFoodDays)
            active.Add("food", "Food reserve is below the configured number of days.");
        if (settings.AlertHealth > 0 && DashboardSnapshot.AverageHealth(colonists) < settings.AlertHealth / 100f)
            active.Add("health", "Average colonist health is below the configured threshold.");
        if (settings.AlertHostiles > 0 && DashboardSnapshot.VisibleHostiles(map).Count() >= settings.AlertHostiles)
            active.Add("hostile", "Visible enemy count has reached the configured threshold.");
        if (settings.AlertStock)
        {
            foreach (var (resource, minimum) in mod.Dashboard.MinimumStock)
            {
                if (DefDatabase<ThingDef>.GetNamedSilentFail(resource) is { } def && map.resourceCounter.GetCount(def) < minimum)
                    active.Add($"stock-{resource}", $"{def.LabelCap} stock is below {minimum:N0}.");
            }

            int reserveDays = mod.Dashboard.Tiles.Find(tile => tile.Id == "stock")?.ReserveDays ?? 0;
            int tick = Find.TickManager.TicksGame;
            if (reserveDays > 0 && map.GetComponent<DashboardHistory>().TrendBaseline(tick) is { } past)
            {
                double scaledDays = reserveDays * (double)GenDate.TicksPerDay / (tick - past.Tick);
                foreach (var (resource, priorCount) in past.Counts)
                {
                    if (mod.Dashboard.MinimumStock.ContainsKey(resource) ||
                        DefDatabase<ThingDef>.GetNamedSilentFail(resource) is not { } def) continue;
                    int count = map.resourceCounter.GetCount(def);
                    double minimum = Math.Ceiling(Math.Clamp((priorCount - count) * scaledDays, 0d, int.MaxValue));
                    if (count < minimum) active.Add($"stock-{resource}", $"{def.LabelCap} is below its automatic reserve.");
                }
            }
        }

        foreach (var (id, message) in active)
        {
            if (previous?.ContainsKey(id) != true) Notify($"{map.Parent?.LabelCap}  ·  {message}");
        }

        alerts[map.uniqueID] = active;
    }

    private void Notify(string message)
    {
        notifications.Insert(0, $"{Clock}  ·  {message}");
        if (notifications.Count > 100) notifications.RemoveAt(100);
    }
}

internal sealed class DashboardAction(string title, Func<bool>? undo)
{
    public string Title { get; } = title;
    public Func<bool>? Undo { get; private set; } = undo;
    public string? Status { get; private set; }

    public void TryUndo()
    {
        if (Undo is not { } restore) return;
        bool restored = restore();
        Status = restored ? "Undone" : "State changed";
        Undo = null;
        Messages.Message(restored ? $"Undone: {Title}" : "The original state has changed. Undo skipped.",
            restored ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }
}
