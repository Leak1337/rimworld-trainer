using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static class GravshipLaunchStatus
{
    // Building_GravEngine.CanLaunch uses this minimum before a route is chosen.
    private const float MinimumLaunchFuel = 10f;

    internal readonly record struct Blocker(string Name, string Detail);

    public static List<Blocker> Check(Building_GravEngine engine, CompGravshipFacility[] facilities, float fuel, float capacity)
    {
        Map map = engine.Map;
        var blockers = new List<Blocker>();
        if (map.generatorDef?.pocketMapProperties?.canLaunchGravship == false)
        {
            string location = map.generatorDef.label.NullOrEmpty() ? map.generatorDef.defName : map.generatorDef.LabelCap;
            blockers.Add(new("Launch site", $"Gravships cannot launch from {location}."));
        }
        if (engine.ValidSubstructureNoRegen.Count == 0)
            blockers.Add(new("Substructure", "Build gravship substructure under the engine and connect it to the ship."));

        int range = engine.MaxLaunchDistance;
        CompPilotConsole[] linkedConsoles = facilities.OfType<CompPilotConsole>().ToArray();
        CompGravshipFacility[] installed = linkedConsoles.Length == 0 || capacity <= 0f || range <= 0
            ? map.listerBuildings.allBuildingsColonist.Select(building => building.GetComp<CompGravshipFacility>())
                .OfType<CompGravshipFacility>().Where(part => part.engine is null || part.engine == engine).ToArray()
            : facilities;
        CompPilotConsole[] consoles = linkedConsoles.Length > 0 ? linkedConsoles : installed.OfType<CompPilotConsole>().ToArray();
        var consoleChecks = consoles.Select(console => (Console: console, Blockers: CheckConsole(console, engine))).ToArray();
        var usableConsoles = consoleChecks.Where(check => check.Blockers.Count == 0).Select(check => check.Console).ToArray();
        if (consoles.Length == 0)
        {
            blockers.Add(new("Pilot console", "Install a pilot console on connected gravship substructure."));
        }
        else if (usableConsoles.Length == 0)
        {
            blockers.AddRange(consoleChecks.OrderBy(check => check.Blockers.Count).First().Blockers);
        }

        if (capacity <= 0f)
        {
            blockers.Add(new("Fuel tank", installed.Any(facility => facility.Props.providesFuel)
                ? "Connect a working fuel tank on supported gravship substructure."
                : "Install a fuel tank on connected gravship substructure."));
        }
        else if (fuel < MinimumLaunchFuel)
        {
            blockers.Add(new("Chemfuel", $"Add {MinimumLaunchFuel - fuel:0.##} chemfuel to begin launch ({fuel:0.##}/{MinimumLaunchFuel:0.##})."));
        }

        if (range <= 0)
            blockers.Add(new("Thrusters", ThrusterRequirement(installed, engine)));

        int cooldown = engine.cooldownCompleteTick - GenTicks.TicksGame;
        if (cooldown > 0)
            blockers.Add(new("Engine cooldown", $"Wait {cooldown.ToStringTicksToPeriod()} before starting another launch."));

        // Keep the native console check as the final authority when all known hardware checks pass.
        if (blockers.Count == 0)
        {
            var reports = usableConsoles.Select(console => (Console: console, Report: console.CanUseNow())).ToArray();
            usableConsoles = reports.Where(check => check.Report.Accepted).Select(check => check.Console).ToArray();
            if (usableConsoles.Length == 0)
                blockers.Add(new("Launch unavailable", reports.FirstOrDefault().Report.Reason ?? "The pilot console cannot start a launch."));
        }

        AddPilotBlocker(map, usableConsoles, blockers);
        return blockers;
    }

    private static List<Blocker> CheckConsole(CompPilotConsole console, Building_GravEngine engine)
    {
        var blockers = new List<Blocker>();
        if (console.parent.TryGetComp<CompBreakdownable>() is { BrokenDown: true })
            blockers.Add(new("Pilot console", "Repair the broken pilot console."));
        if (!engine.ValidSubstructureAt(console.parent.InteractionCell))
            blockers.Add(new("Console access", "Extend connected substructure under the pilot console's interaction cell."));
        if (console.engine != engine || !console.CanBeActive)
        {
            string detail = console.parent.TryGetComp<CompPowerTrader>() is { PowerOn: false }
                ? "Restore power to the pilot console."
                : "Move the pilot console onto supported substructure connected to the engine.";
            blockers.Add(new("Pilot console connection", detail));
        }
        return blockers;
    }

    private static string ThrusterRequirement(CompGravshipFacility[] facilities, Building_GravEngine engine)
    {
        CompGravshipThruster[] thrusters = facilities.OfType<CompGravshipThruster>().ToArray();
        if (thrusters.Length == 0)
            return "Install and connect a thruster with a clear exhaust.";

        string[] fixes = thrusters.Select(thruster =>
        {
            Thing parent = thruster.parent;
            if (!engine.OnValidSubstructure(parent))
                return "Move a thruster onto supported substructure.";
            if (thruster.Breakdownable.BrokenDown)
                return "Repair a broken thruster.";
            if (CompGravshipThruster.IsBlocked(parent.def, engine.Map, parent.Position, parent.Rotation, out Thing obstacle, out _))
                return obstacle is not null ? $"Clear {obstacle.LabelShort} from the exhaust." : "Clear substructure from the exhaust.";
            if (!CompGravshipThruster.IsOutdoors(parent.def, engine.Map, parent.Position, parent.Rotation))
                return "Vent the exhaust outdoors.";
            return parent.TryGetComp<CompPowerTrader>() is { PowerOn: false }
                ? "Restore power to a thruster."
                : "Connect a thruster on supported substructure.";
        }).Distinct(StringComparer.Ordinal).ToArray();
        return $"At least one thruster must work. {string.Join(" ", fixes)}";
    }

    private static void AddPilotBlocker(Map map, CompPilotConsole[] consoles, List<Blocker> blockers)
    {
        RitualRole? pilotRole = DefDatabase<RitualBehaviorDef>.GetNamedSilentFail("GravshipLaunch")?.roles
            .FirstOrDefault(role => role.id == "pilot");
        Pawn[] pilots = map.mapPawns.FreeColonistsSpawned.Where(pawn => pawn.IsColonistPlayerControlled && !pawn.Downed
            && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Moving)
            && pawn.skills is { } skills && !skills.GetSkill(SkillDefOf.Intellectual).TotallyDisabled
            && (pilotRole?.AppliesToPawn(pawn, out _, TargetInfo.Invalid, skipReason: true) ?? true)).ToArray();
        if (pilots.Length == 0)
            blockers.Add(new("Pilot", "An adult player-controlled colonist on this map must be able to move and do intellectual work."));
        else if (consoles.Length > 0 && !pilots.Any(pawn => consoles.Any(console =>
                     pawn.CanReach(console.parent, PathEndMode.InteractionCell, Danger.Deadly))))
            blockers.Add(new("Pilot access", "Clear a path to the pilot console for an eligible colonist."));
    }
}
