using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class PawnDuplicate
{
    internal static Pawn? Create(Map map, Pawn source, PawnProfiles profiles, bool includeRelationships = false)
    {
        if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(source, map)) return null;
        PawnProfileTemplate template = profiles.Capture(source);
        Pawn? clone = PawnExtraActions.Spawn(map, source, source.ageTracker.AgeBiologicalYears, source.gender, 0,
            source.kindDef, source.Ideo);
        if (clone is null) return null;

        CopyGenes(source, clone);
        profiles.Paste([clone], template);
        CopyHealth(source, clone);
        CopyImmunity(source, clone);
        CopyRelations(source, clone, includeRelationships);
        PawnExtraActions.CopyGear(source, clone);
        PawnFields.Visuals(clone);
        return clone;
    }

    private static void CopyGenes(Pawn source, Pawn clone)
    {
        if (!ModsConfig.BiotechActive || source.genes is not { } original || clone.genes is not { } current) return;
        try
        {
            foreach (Gene gene in current.GenesListForReading.ToArray())
            {
                bool xenogene = current.IsXenogene(gene);
                if (xenogene ? original.HasXenogene(gene.def) : original.HasEndogene(gene.def)) continue;
                current.RemoveGene(gene);
            }

            foreach (Gene gene in original.Endogenes)
                if (!current.HasEndogene(gene.def)) current.AddGene(gene.def, xenogene: false);
            foreach (Gene gene in original.Xenogenes)
                if (!current.HasXenogene(gene.def)) current.AddGene(gene.def, xenogene: true);

            if (original.GetFirstGeneOfType<Gene_Hemogen>() is { } sourceHemogen &&
                current.GetFirstGeneOfType<Gene_Hemogen>() is { } copiedHemogen)
                copiedHemogen.Value = sourceHemogen.Value;
            current.SetXenotypeDirect(original.Xenotype);
        }
        catch (Exception exception)
        {
            Log.Warning($"[RimWorld Trainer] Could not copy all genes: {exception.Message}");
        }
    }

    private static void CopyRelations(Pawn source, Pawn clone, bool includeRelationships)
    {
        if (source.relations is null || clone.relations is null) return;
        foreach (DirectPawnRelation relation in source.relations.DirectRelations.ToArray())
        {
            if (!includeRelationships && relation.def != PawnRelationDefOf.Parent || relation.otherPawn is null ||
                relation.otherPawn == clone || relation.otherPawn == source ||
                clone.relations.DirectRelationExists(relation.def, relation.otherPawn)) continue;
            try { clone.relations.AddDirectRelation(relation.def, relation.otherPawn); }
            catch (Exception exception)
            {
                Log.Warning($"[RimWorld Trainer] Could not copy relation {relation.def.defName}: {exception.Message}");
            }
        }
    }

    private static void CopyHealth(Pawn source, Pawn clone)
    {
        if (source.RaceProps.body != clone.RaceProps.body) return;
        foreach (Hediff condition in source.health.hediffSet.hediffs.Where(CanCopy).OrderBy(HealthOrder).ToArray())
        {
            try
            {
                BodyPartRecord? part = condition.Part;
                if (part is not null && clone.health.hediffSet.PartIsMissing(part)) continue;

                Hediff? existing = clone.health.hediffSet.hediffs.FirstOrDefault(candidate =>
                    candidate.def == condition.def && candidate.Part == part);
                if (existing is not null && condition is not Hediff_Injury)
                {
                    if (condition is Hediff_MissingPart or Hediff_AddedPart) continue;
                    existing.Severity = condition.Severity;
                    clone.health.Notify_HediffChanged(existing);
                    continue;
                }

                Hediff copy = HediffMaker.MakeHediff(condition.def, clone, part);
                copy.Severity = condition.Severity;
                if (condition is Hediff_Injury && copy is Hediff_Injury)
                {
                    copy.CopyFrom(condition);
                    if (condition.IsPermanent() && copy is HediffWithComps withComps &&
                        withComps.GetComp<HediffComp_GetsPermanent>() is { } permanence)
                        permanence.IsPermanent = true;
                }
                clone.health.AddHediff(copy, part);
                if (clone.Dead) break;
            }
            catch (Exception exception)
            {
                Log.Warning($"[RimWorld Trainer] Could not copy {condition.def.defName}: {exception.Message}");
            }
        }
    }

    private static void CopyImmunity(Pawn source, Pawn clone)
    {
        foreach (ImmunityRecord original in source.health.immunity.ImmunityListForReading)
        {
            clone.health.immunity.TryAddImmunityRecord(original.hediffDef, original.source);
            if (clone.health.immunity.GetImmunityRecord(original.hediffDef) is { } copy)
                copy.immunity = original.immunity;
        }
    }

    private static bool CanCopy(Hediff condition)
    {
        if (condition.def.pregnant || condition is Hediff_ChemicalDependency) return false;
        // A newly generated colonist needs independent trackers for conditions that own external game state.
        return condition is Hediff_Injury or Hediff_AddedPart or Hediff_MissingPart ||
            condition.def.IsAddiction || BasicCheatRules.IsDisease(condition) ||
            condition.def.defName.EndsWith("Tolerance", StringComparison.OrdinalIgnoreCase) ||
            condition.def.countsAsAddedPartOrImplant && condition.Part is not null;
    }

    private static int HealthOrder(Hediff condition)
    {
        if (condition is Hediff_MissingPart) return 2;
        return condition is Hediff_AddedPart ? 0 : 1;
    }
}
