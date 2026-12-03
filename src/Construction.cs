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

    public static bool CanFinish(Thing thing, Map map, Pawn builder)
    {
        if (!IsOwnedPlan(thing, map) || TryGetBuilding(thing) is not { } building ||
            GenConstruct.FirstBlockingThing(thing, builder) is not null)
        {
            return false;
        }

        ThingDef? stuff = thing is Frame frame ? frame.Stuff : ((Blueprint_Build)thing).EntityToBuildStuff();
        return (!building.MadeFromStuff || stuff is not null) &&
            GenConstruct.CanBuildOnTerrain(building, thing.Position, map, thing.Rotation, thing, stuff) &&
            !thing.OccupiedRect().Cells.Any(cell => map.thingGrid.ThingsListAtFast(cell).Any(occupant => occupant is Pawn));
    }

    public static void Finish(IReadOnlyList<Thing> plans, Map map, Pawn builder)
    {
        if (TrainerUi.CurrentMap != map || !IsBuilder(builder, map))
        {
            Messages.Message("The original map or builder is no longer available.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        int finished = 0;
        foreach (Thing plan in plans)
        {
            if (!IsBuilder(builder, map) || !CanFinish(plan, map, builder))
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

        Messages.Message($"Finished {finished} of {plans.Count} selected construction plans.",
            finished == plans.Count ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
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
