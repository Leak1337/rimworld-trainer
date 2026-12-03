using HarmonyLib;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class WorldControl
{
    private static bool manualRaid;
    internal static bool RaidSwitchAvailable { get; private set; }
    internal static bool SpeedAvailable { get; private set; }

    internal static void Install()
    {
        var harmony = new Harmony("leak1337.rimworldtrainer.world");
        RaidSwitchAvailable = Patch(nameof(AllowIncident), typeof(IncidentWorker), nameof(IncidentWorker.TryExecute));
        SpeedAvailable = Patch(nameof(AdjustSpeed), typeof(TickManager), "get_TickRateMultiplier", postfix: true);

        bool Patch(string hook, Type owner, string method, bool postfix = false)
        {
            try
            {
                var target = AccessTools.Method(owner, method) ?? throw new MissingMethodException(owner.FullName, method);
                var implementation = new HarmonyMethod(typeof(WorldControl), hook);
                harmony.Patch(target, prefix: postfix ? null : implementation, postfix: postfix ? implementation : null);
                return true;
            }
            catch (Exception exception)
            {
                Log.Error($"[RimWorld Trainer] Could not enable {hook}: {exception}");
                return false;
            }
        }
    }

    private static bool AllowIncident(IncidentWorker __instance, ref bool __result)
    {
        if (manualRaid || __instance.def != IncidentDefOf.RaidEnemy ||
            DashboardSession.CurrentSession?.BlockRaids != true) return true;
        __result = false;
        return false;
    }

    private static void AdjustSpeed(ref float __result)
    {
        if (__result > 0f && DashboardSession.CurrentSession is { WorldSpeed: > 1 } session)
            __result *= session.WorldSpeed;
    }

    internal static void FireIncident(Map map, IncidentDef incident, float? points = null)
    {
        IncidentParms parameters = StorytellerUtility.DefaultParmsNow(incident.category, map);
        parameters.forced = true;
        if (points is { } strength) parameters.points = strength;
        bool wasManual = manualRaid;
        manualRaid = incident == IncidentDefOf.RaidEnemy;
        bool started;
        try { started = incident.Worker.TryExecute(parameters); }
        finally { manualRaid = wasManual; }
        Report(started ? $"Started {incident.LabelCap}." : $"{incident.LabelCap} could not start on this map.", started);
    }

    internal static void ConfirmMap(Map map, string preview, Action apply)
    {
        Game? game = Current.Game;
        TrainerUi.ConfirmChange(preview, () =>
        {
            if (Current.Game != game || TrainerUi.CurrentMap != map)
            {
                Report("The original map is no longer active.", false);
                return;
            }
            apply();
        });
    }

    internal static void SetHour(Map map, int hour)
    {
        int delta = (hour * GenDate.TicksPerHour - GenLocalDate.DayTick(map) + GenDate.TicksPerDay) % GenDate.TicksPerDay;
        AdvanceCalendar(delta, $"Set the local time to {hour:00}:00.");
    }

    internal static void SetSeason(Map map, Season desired)
    {
        var position = Find.WorldGrid.LongLatOf(map.Tile);
        long start = Find.TickManager.TicksAbs;
        for (int delta = 0; delta <= GenDate.TicksPerYear; delta += GenDate.TicksPerDay)
        {
            if (GenDate.Season(start + delta, position) != desired) continue;
            AdvanceCalendar(delta, $"Set the local season to {desired.LabelCap()}.");
            return;
        }
        Report($"{desired.LabelCap()} does not occur at this location.", false);
    }

    private static void AdvanceCalendar(int delta, string result)
    {
        TickManager clock = Find.TickManager;
        if ((long)clock.TicksAbs + delta >= int.MaxValue)
        {
            Report("The calendar is already at its maximum supported date.", false);
            return;
        }
        clock.gameStartAbsTick += delta;
        Report(result);
    }

    internal static void Report(string message, bool success = true)
    {
        if (success) DashboardSession.Record(message);
        Messages.Message(message, success ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }
}

public sealed class TrainerTemperatureCondition : GameCondition
{
    private float offset;

    public override float TemperatureOffset() => offset;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref offset, "trainerTemperatureOffset");
    }

    internal static TrainerTemperatureCondition? Active(Map map) =>
        map.gameConditionManager.GetActiveCondition<TrainerTemperatureCondition>();

    internal static void Set(Map map, int degrees)
    {
        TrainerTemperatureCondition? condition = Active(map);
        if (degrees == 0)
        {
            condition?.End();
        }
        else if (condition is not null)
        {
            condition.offset = degrees;
        }
        else if (DefDatabase<GameConditionDef>.GetNamedSilentFail("RimWorldTrainer_Temperature") is { } def)
        {
            var created = (TrainerTemperatureCondition)GameConditionMaker.MakeConditionPermanent(def);
            created.offset = degrees;
            map.gameConditionManager.RegisterCondition(created);
        }
        else
        {
            WorldControl.Report("The temperature condition definition is unavailable.", false);
            return;
        }
        WorldControl.Report(degrees == 0 ? "Cleared the temperature offset." : $"Set temperature offset to {degrees:+0;-0} °C.");
    }
}
