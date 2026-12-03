using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimWorldTrainer;

internal static class ItemSpawn
{
    private const int MaxItems = 1000;
    private const int MaxStacks = 100;

    public static bool CanSpawn(ThingDef item) =>
        item.category == ThingCategory.Item &&
        item.EverHaulable &&
        item.stackLimit > 0 &&
        item.thingClass is { IsAbstract: false } thingClass &&
        typeof(Thing).IsAssignableFrom(thingClass) &&
        !typeof(Corpse).IsAssignableFrom(thingClass) &&
        !typeof(MinifiedThing).IsAssignableFrom(thingClass) &&
        !typeof(UnfinishedThing).IsAssignableFrom(thingClass) &&
        !typeof(Genepack).IsAssignableFrom(thingClass) &&
        !typeof(Xenogerm).IsAssignableFrom(thingClass) &&
        !typeof(Book).IsAssignableFrom(thingClass) &&
        !item.HasComp<CompHatcher>();

    public static int MaxQuantity(ThingDef item) =>
        (int)Math.Min(MaxItems, (long)item.stackLimit * MaxStacks);

    public static Map? CurrentTargetMap => WorldRendererUtility.WorldRendered ? null : Find.CurrentMap;

    public static void BeginTargeting(Map map, ThingDef item, ThingDef? material, int quantity)
    {
        Messages.Message("Click a map cell to place the items nearby.", MessageTypeDefOf.NeutralEvent, false);
        Find.Targeter.BeginTargeting(
            TargetingParameters.ForCell(),
            target => Place(map, target, item, material, quantity));
    }

    private static void Place(Map map, LocalTargetInfo target, ThingDef item, ThingDef? material, int quantity)
    {
        if (CurrentTargetMap != map || !Find.Maps.Contains(map) || !target.IsValid || !target.Cell.InBounds(map))
        {
            Messages.Message("The original map or target cell is no longer available.",
                MessageTypeDefOf.RejectInput, false);
            return;
        }

        int placed = 0;
        try
        {
            while (placed < quantity)
            {
                int stackCount = Math.Min(quantity - placed, item.stackLimit);
                Thing stack = ThingMaker.MakeThing(item, material);
                stack.stackCount = stackCount;

                int placedBefore = placed;
                bool complete = GenPlace.TryPlaceThing(stack, target.Cell, map, ThingPlaceMode.Near,
                    placedAction: (_, count) => placed += count);
                if (complete)
                {
                    // A successful placement accounts for the entire stack, including any merges.
                    placed = placedBefore + stackCount;
                }
                else
                {
                    if (!stack.Spawned && !stack.Destroyed)
                    {
                        stack.Destroy(DestroyMode.Vanish);
                    }

                    break;
                }
            }
        }
        catch (Exception exception)
        {
            Log.Error($"[RimWorld Trainer] Could not place {item.defName}: {exception}");
        }

        string result = placed == quantity
            ? $"Placed {placed} × {item.LabelCap}."
            : $"Placed {placed} of {quantity} × {item.LabelCap}. Try a different cell or a smaller quantity.";
        Messages.Message(result,
            placed == quantity ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }
}
