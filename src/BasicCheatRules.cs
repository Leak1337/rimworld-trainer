using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimWorldTrainer;

internal static class BasicCheatRules
{
    private const int ConstructionInterval = 15;
    private const int MaintenanceInterval = 250;
    private const int ConstructionBatch = 16;

    public static bool IsColonist(Pawn pawn) => !pawn.Dead && pawn.IsFreeColonist;

    public static bool IsDisease(Hediff condition) =>
        condition is not Hediff_Injury && !condition.def.pregnant && (condition.def.isInfection || condition.def.makesSickThought ||
            condition is HediffWithComps withComps && withComps.GetComp<HediffComp_Immunizable>() is not null);

    public static void Tick(Game game, DashboardSession session, int tick)
    {
        if (session.Enabled(BasicCheats.Research)) FinishResearch();
        if (tick % ConstructionInterval == 0 && session.Enabled(BasicCheats.Construction))
        {
            foreach (Map map in game.PlayerHomeMaps) FinishConstruction(map);
        }

        if (tick % MaintenanceInterval != 0) return;
        bool food = session.Enabled(BasicCheats.Food);
        bool rest = session.Enabled(BasicCheats.Rest);
        bool mood = session.Enabled(BasicCheats.Mood);
        bool disease = session.Enabled(BasicCheats.Disease);
        if (!food && !rest && !mood && !disease) return;

        foreach (Map map in game.Maps)
        {
            foreach (Pawn colonist in map.mapPawns.FreeColonists.ToArray())
                MaintainColonist(colonist, food, rest, mood, disease);
            if (food && map.IsPlayerHome) RestockMeals(map);
        }

        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled) continue;
            foreach (Pawn colonist in caravan.PawnsListForReading)
                MaintainColonist(colonist, food, rest, mood, disease);
        }
    }

    private static void MaintainColonist(Pawn pawn, bool food, bool rest, bool mood, bool disease)
    {
        if (!IsColonist(pawn)) return;
        if (food && pawn.needs?.food is { } hunger) hunger.CurLevelPercentage = 1f;
        if (rest && pawn.needs?.rest is { } fatigue) fatigue.CurLevelPercentage = 1f;
        if (mood && pawn.needs?.mood is { } morale) morale.CurLevelPercentage = 1f;
        if (!disease) return;
        foreach (Hediff illness in pawn.health.hediffSet.hediffs.Where(IsDisease).ToArray())
            pawn.health.RemoveHediff(illness);
    }

    private static void RestockMeals(Map map)
    {
        var colonists = map.mapPawns.FreeColonistsSpawned;
        Pawn? recipient = colonists.FirstOrDefault();
        if (recipient is null || ThingDefOf.MealSimple is not { } meal) return;
        int reserve = Math.Clamp(colonists.Count() * 2, 2, 100);
        int existing = map.listerThings.ThingsOfDef(meal).Sum(stack => stack.stackCount);
        existing = Math.Max(existing, map.resourceCounter.GetCount(meal));
        if (existing >= reserve) return;
        Thing stack = ThingMaker.MakeThing(meal);
        stack.stackCount = Math.Min(meal.stackLimit, reserve - existing);
        if (!GenPlace.TryPlaceThing(stack, recipient.Position, map, ThingPlaceMode.Near) && !stack.Spawned && !stack.Destroyed)
            stack.Destroy(DestroyMode.Vanish);
    }

    private static void FinishConstruction(Map map)
    {
        IEnumerable<Thing> plans = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint)
            .Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
            .Where(plan => Construction.IsOwnedPlan(plan, map));
        if (!plans.Any() || Construction.FindBuilder(map) is not { } builder) return;
        Thing[] ready = plans.Where(plan => Construction.BlockedReason(plan, map, builder) is null)
            .Take(ConstructionBatch).ToArray();
        Construction.CompletePlans(ready, map, builder);
    }

    private static void FinishResearch()
    {
        ResearchManager manager = Find.ResearchManager;
        if (manager.GetProject() is { CanStartNow: true } project)
            ColonyProjectsPanel.FinishResearch(manager, project);

        if (!ModsConfig.AnomalyActive) return;
        FinishKnowledge(manager, KnowledgeCategoryDefOf.Basic);
        FinishKnowledge(manager, KnowledgeCategoryDefOf.Advanced);
    }

    private static void FinishKnowledge(ResearchManager manager, KnowledgeCategoryDef category)
    {
        if (manager.GetProject(category) is { CanStartNow: true } project)
            AnomalyPanel.CompleteProject(manager, category, project);
    }
}
