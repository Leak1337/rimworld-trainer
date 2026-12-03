using HarmonyLib;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static partial class PawnExtraActions
{
    private static IEnumerable<(string, Action?)> BiotechActions(Map map, Pawn pawn, Action<string> report)
    {
        if (pawn.genes is { } genes)
        {
            yield return ("Add xenogene", () => ChooseGeneToAdd(map, pawn, genes, xenogene: true, report));
            yield return ("Remove xenogene", () => ChooseGeneToRemove(map, pawn, genes, xenogene: true, report));
            yield return ("Add inherited gene", () => ChooseGeneToAdd(map, pawn, genes, xenogene: false, report));
            yield return ("Remove inherited gene", () => ChooseGeneToRemove(map, pawn, genes, xenogene: false, report));
            yield return ("Replace genes with a xenotype's package", () => Choose("Xenotype",
                DefDatabase<XenotypeDef>.AllDefsListForReading, def => def.LabelCap,
                def => Confirm(map, pawn, $"Replace the xenotype and apply {def.LabelCap}'s genes?",
                    () => genes.SetXenotype(def), report)));
        }

        if (pawn.mechanitor is not null)
        {
            yield return ("Enable +20 mechanitor bandwidth", () => Confirm(map, pawn, "Add the trainer bandwidth implant?",
                () =>
                {
                    if (DefDatabase<HediffDef>.GetNamedSilentFail("RimWorldTrainer_BandwidthBoost") is { } boost)
                        pawn.health.GetOrAddHediff(boost);
                }, report));
        }

        if (pawn.health.hediffSet.hediffs.FirstOrDefault(condition => condition.def.pregnant) is { } pregnancy)
        {
            yield return ("Edit pregnancy progress", () => Number("Gestation (%)", pregnancy.Severity * 100f, 0f, 99.9f,
                progress => Confirm(map, pawn, $"Set gestation to {progress:0.#}%?",
                    () => SetSeverity(pawn, pregnancy, progress / 100f), report)));
            yield return ("Remove pregnancy", () => Confirm(map, pawn, $"Remove {pawn.LabelShortCap}'s pregnancy?",
                () => { if (pawn.health.hediffSet.hediffs.Contains(pregnancy)) pawn.health.RemoveHediff(pregnancy); }, report));
        }

        if (pawn.gender == Gender.Female && pawn.ageTracker.Adult && pawn.health.hediffSet.hediffs.All(condition => !condition.def.preventsPregnancy))
        {
            yield return ("Start pregnancy", () => Confirm(map, pawn, $"Start a pregnancy for {pawn.LabelShortCap}?",
                () =>
                {
                    if (pawn.gender == Gender.Female && pawn.ageTracker.Adult &&
                        pawn.health.hediffSet.hediffs.All(condition => !condition.def.preventsPregnancy))
                        pawn.health.AddHediff(HediffDefOf.PregnantHuman);
                }, report));
        }

        if (!pawn.ageTracker.Adult)
        {
            yield return ("Edit growth points", () => Number("Growth points",
                GrowthPoints(pawn.ageTracker), 0f, 300f, points => Confirm(map, pawn, $"Set growth points to {points:0.#}?",
                    () => GrowthPoints(pawn.ageTracker) = points, report)));
        }
    }

    private static void ChooseGeneToAdd(Map map, Pawn pawn, Pawn_GeneTracker genes, bool xenogene, Action<string> report)
    {
        bool Eligible(GeneDef def) => !genes.HasEndogene(def) && !genes.HasXenogene(def) &&
            (def.prerequisite is null || genes.HasActiveGene(def.prerequisite));

        Choose(xenogene ? "New xenogene" : "New inherited gene", DefDatabase<GeneDef>.AllDefsListForReading.Where(Eligible),
            def => $"{def.LabelCap} ({def.defName})", def =>
            {
                string[] conflicts = genes.GenesListForReading.Where(existing =>
                    def.ConflictsWith(existing.def) || existing.def.ConflictsWith(def))
                    .Select(existing => existing.def.LabelCap.ToString()).ToArray();
                string note = conflicts.Length == 0 ? "" : $" RimWorld will resolve conflicts with {string.Join(", ", conflicts)}.";
                Confirm(map, pawn, $"Add {def.LabelCap} as an {(xenogene ? "installed xenogene" : "inherited gene")}?{note}",
                    () =>
                    {
                        if (Eligible(def)) genes.AddGene(def, xenogene);
                    }, report);
            });
    }

    private static void ChooseGeneToRemove(Map map, Pawn pawn, Pawn_GeneTracker genes, bool xenogene, Action<string> report)
    {
        List<Gene> source = xenogene ? genes.Xenogenes : genes.Endogenes;
        bool Eligible(Gene gene) => source.Contains(gene) &&
            genes.GenesListForReading.All(existing => existing.def.prerequisite != gene.def);

        Choose(xenogene ? "Installed xenogene" : "Inherited gene", source.Where(Eligible),
            gene => $"{gene.def.LabelCap} ({gene.def.defName})",
            gene => Confirm(map, pawn, $"Remove {gene.def.LabelCap}?",
                () =>
                {
                    if (Eligible(gene)) genes.RemoveGene(gene);
                }, report));
    }

    private static readonly AccessTools.FieldRef<Pawn_AgeTracker, float> GrowthPoints =
        AccessTools.FieldRefAccess<Pawn_AgeTracker, float>("growthPoints");

    private static IEnumerable<(string, Action?)> RoyaltyActions(Map map, Pawn pawn, Action<string> report)
    {
        HediffDef? psylink = DefDatabase<HediffDef>.GetNamedSilentFail("PsychicAmplifier");
        if (psylink is not null)
        {
            var current = pawn.health.hediffSet.GetFirstHediffOfDef(psylink) as Hediff_Psylink;
            yield return ("Set psylink level", () => Number("Psylink level (1–6)", current?.level ?? 1, 1, 6, level =>
                Confirm(map, pawn, $"Set psylink level to {(int)level}?",
                    () =>
                    {
                        if (pawn.health.GetOrAddHediff(psylink) is Hediff_Psylink link)
                            link.ChangeLevel((int)level - link.level, false);
                    }, report)));
        }

        if (pawn.abilities is { } abilities)
        {
            yield return ("Unlock a psycast", () => Choose("Psycast",
                DefDatabase<AbilityDef>.AllDefsListForReading.Where(def => def.IsPsycast && abilities.GetAbility(def) is null),
                def => def.LabelCap, def => Confirm(map, pawn, $"Unlock {def.LabelCap}?",
                    () => abilities.GainAbility(def), report)));
        }

        if (pawn.royalty is { } royalty)
        {
            yield return ("Grant or change a royal title", () => Choose("Royal faction",
                Find.FactionManager.AllFactionsVisible.Where(faction => faction.def.HasRoyalTitles && !faction.defeated),
                faction => faction.Name, faction => Choose("Title", faction.def.RoyalTitlesAllInSeniorityOrderForReading,
                    title => title.LabelCap, title => Confirm(map, pawn, $"Set title to {title.LabelCap}?",
                        () => royalty.SetTitle(faction, title, false, false, false), report))));
        }
    }

    private static IEnumerable<(string, Action?)> IdeologyActions(Map map, Pawn pawn, Action<string> report)
    {
        if (pawn.Ideo is not { } ideology) yield break;
        yield return ("Assign an ideology role", () => Choose("Role",
            ideology.RolesListForReading.Where(role => role.RequirementsMet(pawn)),
            role => role.LabelCap, role => Confirm(map, pawn, $"Assign {role.LabelCap}?",
                () => { if (pawn.Ideo == ideology && role.RequirementsMet(pawn)) role.Assign(pawn, true); }, report)));
        if (ideology.GetRole(pawn) is { } current)
            yield return ("Remove ideology role", () => Confirm(map, pawn, $"Remove {current.LabelCap}?",
                () => { if (current.IsAssigned(pawn)) current.Unassign(pawn, true); }, report));
        yield return ("Run a conversion attempt", () => Choose("Target ideology",
            Find.IdeoManager.IdeosListForReading.Where(ideo => ideo != ideology), def => def.name,
            ideo => Confirm(map, pawn, $"Apply a full-strength conversion attempt toward {ideo.name}?",
                () => pawn.ideo.IdeoConversionAttempt(1f, ideo), report)));
    }

    private static IEnumerable<(string, Action?)> AnomalyActions(Map map, Pawn pawn, Action<string> report)
    {
        if (pawn.mutant is { Def: var mutant } tracker && mutant == MutantDefOf.Ghoul)
        {
            yield return ("Revert ghoul transformation", () => Confirm(map, pawn, "Revert ghoul transformation?",
                () => tracker.Revert(), report));
        }
        else if (!pawn.IsMutant && MutantDefOf.Ghoul is { } ghoul)
        {
            yield return ("Turn into a ghoul", () => Confirm(map, pawn, $"Transform {pawn.LabelShortCap} into a ghoul?",
                () =>
                {
                    pawn.mutant = new Pawn_MutantTracker(pawn, ghoul, RotStage.Fresh);
                    pawn.mutant.Turn();
                }, report));
        }

        yield return ("Remove an Anomaly condition", () => Choose("Anomaly condition",
            pawn.health.hediffSet.hediffs.Where(hediff => IsFrom(hediff.def, "ludeon.rimworld.anomaly")),
            ConditionName, condition => Confirm(map, pawn, $"Remove {condition.Label}?",
                () => { if (pawn.health.hediffSet.hediffs.Contains(condition)) pawn.health.RemoveHediff(condition); }, report)));
        if (pawn.abilities is { } abilities)
        {
            yield return ("Add or remove an Anomaly ability", () => Choose("Anomaly ability",
                DefDatabase<AbilityDef>.AllDefsListForReading.Where(def => IsFrom(def, "ludeon.rimworld.anomaly")),
                def => def.LabelCap, def => Confirm(map, pawn, $"Toggle {def.LabelCap}?",
                    () =>
                    {
                        if (abilities.GetAbility(def) is null) abilities.GainAbility(def);
                        else abilities.RemoveAbility(def);
                    }, report)));
        }
    }

    private static IEnumerable<(string, Action?)> OdysseyActions(Map map, Pawn pawn, Action<string> report)
    {
        if (pawn.flight is { } flight)
        {
            yield return (flight.Flying ? "Land" : "Take off", flight.Flying || flight.CanFlyNow ? () => Confirm(map, pawn,
                $"Change flight state for {pawn.LabelShortCap}?",
                () =>
                {
                    if (flight.Flying) flight.ForceLand();
                    else if (flight.CanFlyNow) flight.StartFlying();
                }, report) : null);
        }

        yield return ("Inspect Odyssey stats", () => Choose("Odyssey pawn stats",
            DefDatabase<StatDef>.AllDefsListForReading.Where(def => IsFrom(def, "ludeon.rimworld.odyssey") &&
                def.category?.defName.StartsWith("Pawn", StringComparison.OrdinalIgnoreCase) == true),
            def => $"{def.LabelCap}: {pawn.GetStatValue(def):0.####}", def => report(def.defName)));
    }

    private static bool IsFrom(Def def, string package) =>
        string.Equals(def.modContentPack?.PackageId, package, StringComparison.OrdinalIgnoreCase);
}
