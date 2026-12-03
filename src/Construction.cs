using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class Construction
{
    public static bool IsOwnedPlan(Thing thing, Map map) =>
        thing.Spawned && thing.Map == map && thing.Faction == Faction.OfPlayer && TryGetBuilding(thing) is not null;

    public static Pawn? FindBuilder(Map map) => map.mapPawns.FreeColonistsSpawned
        .Where(pawn => IsBuilder(pawn, map))
        .OrderByDescending(pawn => pawn.skills.GetSkill(SkillDefOf.Construction).Level)
        .ThenBy(pawn => pawn.thingIDNumber)
        .FirstOrDefault();

    public static string? BlockedReason(Thing thing, Map map, Pawn builder)
    {
        if (!IsOwnedPlan(thing, map) || TryGetBuilding(thing) is not { } building) return "Plan no longer available";
        if (GenConstruct.FirstBlockingThing(thing, builder) is { } blocker) return $"Blocked by {blocker.LabelShort}";

        ThingDef? stuff = thing is Frame frame ? frame.Stuff : ((Blueprint_Build)thing).EntityToBuildStuff();
        if (building.MadeFromStuff && stuff is null) return "Missing building material type";
        if (!GenConstruct.CanBuildOnTerrain(building, thing.Position, map, thing.Rotation, thing, stuff))
            return "Unsuitable terrain";
        if (thing.OccupiedRect().Cells.Any(cell => map.thingGrid.ThingsListAtFast(cell).Any(occupant => occupant is Pawn)))
            return "Pawn in the footprint";
        return null;
    }

    public static void Finish(IReadOnlyList<Thing> plans, Map map, Pawn builder)
    {
        if (TrainerUi.CurrentMap != map || !IsBuilder(builder, map))
        {
            Messages.Message("The original map or builder is no longer available.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        int finished = CompletePlans(plans, map, builder);
        string summary = $"Finished {finished} of {plans.Count} selected construction plans.";
        if (finished > 0) DashboardSession.Record(summary);
        Messages.Message(summary,
            finished == plans.Count ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }

    internal static int CompletePlans(IReadOnlyList<Thing> plans, Map map, Pawn builder)
    {
        int finished = 0;
        foreach (Thing plan in plans)
        {
            if (!IsBuilder(builder, map) || BlockedReason(plan, map, builder) is not null)
            {
                continue;
            }

            var position = plan.Position;
            ThingDef? building = TryGetBuilding(plan);
            try
            {
                Frame? frame = plan as Frame;
                if (plan is Blueprint_Build blueprint &&
                    blueprint.TryReplaceWithSolidThing(builder, out Thing result, out _))
                {
                    frame = result as Frame;
                }

                if (frame is { Spawned: true })
                {
                    frame.CompleteConstruction(builder);
                }

                if (!plan.Spawned && map.thingGrid.ThingsListAtFast(position)
                    .Any(thing => thing.def == building && thing.Faction == Faction.OfPlayer))
                {
                    finished++;
                }
            }
            catch (Exception exception)
            {
                Log.Error($"[RimWorld Trainer] Could not finish building at {position}: {exception}");
            }
        }

        return finished;
    }

    private static bool IsBuilder(Pawn pawn, Map map) => ColonistActions.IsAvailable(pawn, map) && !pawn.Downed &&
        pawn.skills?.GetSkill(SkillDefOf.Construction) is { TotallyDisabled: false };

    private static ThingDef? TryGetBuilding(Thing thing)
    {
        BuildableDef? target = thing switch
        {
            Blueprint_Build blueprint => blueprint.EntityToBuild(),
            Frame frame => frame.def.entityDefToBuild,
            _ => null
        };
        return target is ThingDef { category: ThingCategory.Building } building ? building : null;
    }
}
