using RimWorld;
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

    public static string ItemName(ThingDef item, ThingDef? material) =>
        material is null ? item.LabelCap.ToString() : $"{material.LabelCap} {item.label}";

    public static void BeginTargeting(Map map, ThingDef item, ThingDef? material, int quantity,
        Action<string> recordResult, Action finished)
    {
        Messages.Message($"Choose a cell for {quantity} × {ItemName(item, material)}. Esc or right-click cancels.",
            MessageTypeDefOf.NeutralEvent, false);
        Find.Targeter.BeginTargeting(
            TargetingParameters.ForCell(),
            target => recordResult(Place(map, target, item, material, quantity)),
            actionWhenFinished: finished);
    }

    private static string Place(Map map, LocalTargetInfo target, ThingDef item, ThingDef? material, int quantity)
    {
        if (TrainerUi.CurrentMap != map || !Find.Maps.Contains(map) || !target.IsValid || !target.Cell.InBounds(map))
        {
            const string unavailable = "The original map or target cell is no longer available.";
            Messages.Message(unavailable, MessageTypeDefOf.RejectInput, false);
            return unavailable;
        }

        int placed = 0;
        Thing? stack = null;
        try
        {
            while (placed < quantity)
            {
                int stackCount = Math.Min(quantity - placed, item.stackLimit);
                stack = ThingMaker.MakeThing(item, material);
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
                    break;
                }

                stack = null;
            }
        }
        catch (Exception exception)
        {
            Log.Error($"[RimWorld Trainer] Could not place {item.defName}: {exception}");
        }
        finally
        {
            if (stack is { Spawned: false, Destroyed: false })
            {
                stack.Destroy(DestroyMode.Vanish);
            }
        }

        string itemName = ItemName(item, material);
        string result = placed == quantity
            ? $"Placed {placed} × {itemName}."
            : $"Placed {placed} of {quantity} × {itemName}. Try another cell or a smaller amount.";
        if (placed > 0) DashboardSession.Record(result);
        Messages.Message(result,
            placed == quantity ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
        return result;
    }
}
