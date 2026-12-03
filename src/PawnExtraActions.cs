using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static partial class PawnExtraActions
{
    internal static IEnumerable<string> Groups
    {
        get
        {
            yield return "Advanced";
            yield return "Automation";
            if (ModsConfig.BiotechActive) yield return "Biotech";
            if (ModsConfig.RoyaltyActive) yield return "Royalty";
            if (ModsConfig.IdeologyActive) yield return "Ideology";
            if (ModsConfig.AnomalyActive) yield return "Anomaly";
            if (ModsConfig.OdysseyActive) yield return "Odyssey";
        }
    }

    internal static IEnumerable<(string Label, Action? Action)> For(
        string group, Map map, Pawn pawn, Pawn[] targets, Action<string> report) => group switch
    {
        "Identity" => IdentityActions(map, pawn, report),
        "Health" => HealthActions(map, pawn, targets, report),
        "Needs and mood" => MoodActions(map, pawn, targets, report),
        "Work and schedule" => WorkActions(map, pawn, targets, report),
        "Equipment" => GearActions(map, pawn, targets, report),
        "Biotech" when ModsConfig.BiotechActive => BiotechActions(map, pawn, report),
        "Royalty" when ModsConfig.RoyaltyActive => RoyaltyActions(map, pawn, report),
        "Ideology" when ModsConfig.IdeologyActive => IdeologyActions(map, pawn, report),
        "Anomaly" when ModsConfig.AnomalyActive => AnomalyActions(map, pawn, report),
        "Odyssey" when ModsConfig.OdysseyActive => OdysseyActions(map, pawn, report),
        "Advanced" => AdvancedActions(map, pawn, report),
        "Automation" => [("Edit automation rules", () => Find.WindowStack.Add(new PawnAutomationWindow(map, targets, report)))],
        _ => []
    };

    private static IEnumerable<(string, Action?)> IdentityActions(Map map, Pawn pawn, Action<string> report)
    {
        yield return ("Change faction", () => Choose("Faction",
            Find.FactionManager.AllFactionsVisible.Where(faction => faction != pawn.Faction && !faction.defeated),
            faction => faction.Name, faction => Confirm(map, pawn,
                $"Transfer {pawn.LabelShortCap} to {faction.Name}? This removes them from your roster.",
                () => pawn.SetFaction(faction), report)));
    }

    private static IEnumerable<(string, Action?)> HealthActions(Map map, Pawn pawn, Pawn[] targets, Action<string> report)
    {
        yield return ("Inspect or edit a body part", () => Choose("Body part", pawn.RaceProps.body.AllParts,
            part => $"{part.LabelCap}  ·  {pawn.health.hediffSet.GetPartHealth(part):0.#} HP",
            part => BodyPartMenu(map, pawn, part, report)));
        yield return ("Remove a health condition", () => Choose("Health condition",
            pawn.health.hediffSet.hediffs.Where(hediff => hediff is not Hediff_MissingPart),
            ConditionName, condition => Confirm(map, pawn, $"Remove {condition.Label}?",
                () =>
                {
                    if (pawn.health.hediffSet.hediffs.Contains(condition)) pawn.health.RemoveHediff(condition);
                }, report)));
        yield return ("Remove diseases and infections", () => GroupConfirm(map, targets, "Remove diseases and infections",
            target => RemoveConditions(target, BasicCheatRules.IsDisease), report));
        yield return ("Remove addictions and withdrawal", () => GroupConfirm(map, targets, "Remove addictions and withdrawal",
            target => RemoveConditions(target, condition => condition.def.IsAddiction || BasicCheatHooks.IsDependency(condition)), report));
        yield return ("Remove current blood loss", () => GroupConfirm(map, targets, "Remove blood loss",
            target => RemoveConditions(target, condition => condition.def == HediffDefOf.BloodLoss), report));
        yield return ("Install an implant", () => Choose("Implant",
            ImplantsFor(pawn, null),
            def => def.LabelCap, def => Confirm(map, pawn, $"Install {def.LabelCap}?",
                () => pawn.health.GetOrAddHediff(def), report)));
    }

    private static void BodyPartMenu(Map map, Pawn pawn, BodyPartRecord part, Action<string> report)
    {
        PawnEditorWindow.Menu([
            ("Restore body part and remove its injuries", () => Confirm(map, pawn, $"Restore {part.Label}?",
                () => pawn.health.RestorePart(part), report)),
            ("Install a compatible replacement or implant", () => Choose("Compatible implants",
                ImplantsFor(pawn, part),
                def => def.LabelCap, def => Confirm(map, pawn, $"Install {def.LabelCap} on {part.Label}?",
                    () =>
                    {
                        if (part.parent is { } parent && pawn.health.hediffSet.PartIsMissing(parent))
                            throw new InvalidOperationException($"Restore {parent.Label} first.");
                        if (def.addedPartProps is not null) pawn.health.RestorePart(part);
                        if (!pawn.health.hediffSet.PartIsMissing(part))
                            pawn.health.GetOrAddHediff(def, part);
                    }, report))),
            ("Remove a condition on this part", () => Choose("Part conditions",
                pawn.health.hediffSet.hediffs.Where(hediff => hediff.Part == part && hediff is not Hediff_MissingPart),
                ConditionName, condition => Confirm(map, pawn, $"Remove {condition.Label} from {part.Label}?",
                    () => { if (pawn.health.hediffSet.hediffs.Contains(condition)) pawn.health.RemoveHediff(condition); }, report)))
        ]);
    }

    private static IEnumerable<HediffDef> ImplantsFor(Pawn pawn, BodyPartRecord? part)
    {
        IEnumerable<RecipeDef> recipes = (pawn.def.AllRecipes ?? [])
            .Where(recipe => recipe.addsHediff?.countsAsAddedPartOrImplant == true);
        IEnumerable<HediffDef> fromRecipes = recipes.Where(recipe => part is null
                ? !recipe.targetsBodyPart
                : recipe.appliedOnFixedBodyParts?.Contains(part.def) == true ||
                  recipe.appliedOnFixedBodyPartGroups?.Any(part.groups.Contains) == true)
            .Select(recipe => recipe.addsHediff);
        IEnumerable<HediffDef> fromDefaults = part is null ? [] :
            DefDatabase<HediffDef>.AllDefsListForReading.Where(def =>
                def.countsAsAddedPartOrImplant && def.defaultInstallPart == part.def);
        return fromRecipes.Concat(fromDefaults).Distinct();
    }

    private static IEnumerable<(string, Action?)> MoodActions(Map map, Pawn pawn, Pawn[] targets, Action<string> report)
    {
        yield return ("End current mental state", () => GroupConfirm(map, targets, "End current mental state",
            target => target.MentalState?.RecoverFromState(), report));
        yield return ("Remove negative mood memories", () => GroupConfirm(map, targets, "Remove negative mood memories", target =>
        {
            if (target.needs?.mood?.thoughts.memories is not { } memories) return;
            foreach (Thought_Memory memory in memories.Memories.Where(memory => memory.CurStage.baseMoodEffect < 0f).ToArray())
                memories.RemoveMemory(memory);
        }, report));
        yield return ("Add a positive mood memory", () => Choose("Positive memory",
            DefDatabase<ThoughtDef>.AllDefsListForReading.Where(def => def.IsMemory && def.stages.Count > 0 &&
                def.stages[0]?.baseMoodEffect > 0f && def.ThoughtClass == typeof(Thought_Memory)),
            def => def.LabelCap, def => GroupConfirm(map, targets, $"Add {def.LabelCap}",
                target => target.needs?.mood?.thoughts.memories.TryGainMemory(def), report)));
        yield return ("Start inspiration", () => Choose("Inspiration",
            DefDatabase<InspirationDef>.AllDefsListForReading, def => def.LabelCap,
            def => GroupConfirm(map, targets, $"Start {def.LabelCap}",
                target => target.mindState?.inspirationHandler.TryStartInspiration(def), report)));
        yield return ("Edit drug tolerance", () => Choose("Drug tolerance",
            pawn.health.hediffSet.hediffs.Where(IsTolerance), ConditionName,
            hediff => Number("Drug tolerance (0–100%)", hediff.Severity * 100f, 0, 100, value =>
                Confirm(map, pawn, $"Set {hediff.Label} to {value:0.#}%?",
                    () => SetSeverity(pawn, hediff, value / 100f), report))));
    }

    private static bool IsTolerance(Hediff condition) =>
        condition.def.defName.EndsWith("Tolerance", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<(string, Action?)> WorkActions(Map map, Pawn pawn, Pawn[] targets, Action<string> report)
    {
        yield return ("Stop current activity", () => GroupConfirm(map, targets, "Interrupt the current activity",
            target => target.jobs?.EndCurrentJob(JobCondition.InterruptForced), report));
        yield return ("End current activity as succeeded", () => GroupConfirm(map, targets, "End the current activity as succeeded",
            target => target.jobs?.EndCurrentJob(JobCondition.Succeeded), report));
        yield return ("Finish or advance the current work step", () =>
        {
            TrainerUi.ConfirmChange($"Advance supported work steps for {targets.Length} colonist(s)?", () =>
            {
                if (TrainerUi.CurrentMap != map) return;
                int advanced = targets.Count(target => PawnJobs.TryFinishWork(target, map));
                string message = $"Advanced {advanced} work step(s).";
                report(message);
                if (advanced > 0) DashboardSession.Record(message);
            });
        });
        yield return ("Assign work at a target", () => Choose("Work activity",
            DefDatabase<WorkGiverDef>.AllDefsListForReading.Where(def => targets.Any(target => PawnJobs.IsAvailable(target, def))),
            def => $"{def.workType.LabelCap} · {def.LabelCap} ({def.defName})",
            def => TargetWork(map, targets, def)));
        yield return ("Assign a manual job", () => Choose("Manual job",
            new[] { JobDefOf.Wait, JobDefOf.Wait_Combat, JobDefOf.Goto }, def => def.defName,
            def =>
            {
                if (def == JobDefOf.Goto) TargetCell(map, targets, "Choose a walkable destination", (target, cell) =>
                    target.jobs.TryTakeOrderedJob(JobMaker.MakeJob(def, cell)), report);
                else GroupConfirm(map, targets, $"Assign {def.defName}", target =>
                {
                    Job job = JobMaker.MakeJob(def);
                    job.expiryInterval = 600;
                    target.jobs.TryTakeOrderedJob(job);
                }, report);
            }));
        yield return ("Teleport to a map cell", () => TargetCell(map, targets, "Choose a teleport destination", (target, cell) =>
        {
            target.Position = cell;
            target.Notify_Teleported();
        }, report));
    }

    private static IEnumerable<(string, Action?)> AdvancedActions(Map map, Pawn pawn, Action<string> report)
    {
        yield return ("Edit an existing health condition's severity", () => Choose("Health condition",
            pawn.health.hediffSet.hediffs.Where(condition => condition is not Hediff_MissingPart && condition.def.maxSeverity > 0f),
            ConditionName, condition => Number($"Severity: {condition.Label}", condition.Severity, 0f,
                Math.Min(condition.def.maxSeverity, 10000f),
                value => Confirm(map, pawn, $"Set {condition.Label}'s severity to {value:0.######}?",
                    () => SetSeverity(pawn, condition, value), report))));
        yield return ("Inspect loaded abilities", () => Choose("Abilities",
            pawn.abilities?.AllAbilitiesForReading ?? [], ability => $"{ability.def.LabelCap} ({ability.def.defName})",
            ability => report($"Ability: {ability.def.defName}")));
    }

    private static void SetSeverity(Pawn pawn, Hediff condition, float value)
    {
        if (!pawn.health.hediffSet.hediffs.Contains(condition)) return;
        condition.Severity = value;
        pawn.health.Notify_HediffChanged(condition);
    }

    private static void RemoveConditions(Pawn pawn, Func<Hediff, bool> predicate)
    {
        foreach (Hediff condition in pawn.health.hediffSet.hediffs.Where(predicate).ToArray())
            if (pawn.health.hediffSet.hediffs.Contains(condition)) pawn.health.RemoveHediff(condition);
    }

    private static string ConditionName(Hediff condition) =>
        $"{condition.LabelCap}{(condition.Part is { } part ? $" · {part.Label}" : "")}";

    internal static Pawn? Spawn(Map map, Pawn? anchor, int? years, Gender? gender, int minimum,
        PawnKindDef? kind = null, Ideo? ideology = null)
    {
        if (TrainerUi.CurrentMap != map) return null;
        IntVec3 origin = anchor is not null && ColonistActions.IsAvailable(anchor, map) ? anchor.Position : map.Center;
        if (!CellFinder.TryRandomClosewalkCellNear(origin, map, 16, out IntVec3 cell, candidate => candidate.GetFirstPawn(map) is null))
        {
            Messages.Message("No walkable spawn cell nearby.", MessageTypeDefOf.RejectInput, false);
            return null;
        }

        Pawn? pawn = null;
        try
        {
            var request = new PawnGenerationRequest(kind ?? PawnKindDefOf.Colonist, Faction.OfPlayer,
                PawnGenerationContext.NonPlayer, map.Tile, forceGenerateNewPawn: true,
                canGeneratePawnRelations: false, fixedBiologicalAge: years, fixedChronologicalAge: years,
                fixedGender: gender == Gender.None ? null : gender, fixedIdeo: ideology,
                developmentalStages: years is >= 0 and < 13 ? DevelopmentalStage.Baby | DevelopmentalStage.Child : DevelopmentalStage.Adult);
            pawn = PawnGenerator.GeneratePawn(request);
            foreach (SkillRecord skill in pawn.skills?.skills ?? [])
                if (!skill.TotallyDisabled && skill.GetLevel(false) < minimum) skill.Level = minimum;
            GenSpawn.Spawn(pawn, cell, map);
            DashboardSession.Record($"Spawned {pawn.LabelShortCap}.");
            return pawn;
        }
        catch (Exception exception)
        {
            if (pawn is { Spawned: false, Destroyed: false }) pawn.Destroy(DestroyMode.Vanish);
            Messages.Message($"Could not spawn a colonist: {exception.Message}", MessageTypeDefOf.RejectInput, false);
            return null;
        }
    }

    private static void TargetWork(Map map, Pawn[] targets, WorkGiverDef def)
    {
        CloseForTargeting();
        Messages.Message($"Choose a target for {def.LabelCap}.", MessageTypeDefOf.NeutralEvent, false);
        Find.Targeter.BeginTargeting(TargetingParameters.ForCell(), target =>
        {
            if (TrainerUi.CurrentMap != map || !target.Cell.InBounds(map)) return;
            int assigned = 0;
            foreach (Pawn pawn in targets)
            {
                try { if (PawnJobs.TryAssign(pawn, map, def, target.Cell)) assigned++; }
                catch (Exception exception) { Log.Warning($"[RimWorld Trainer] Could not assign {def.defName}: {exception.Message}"); }
            }

            Messages.Message(assigned > 0 ? $"Assigned work to {assigned} colonist(s)." : "No available work at this target.",
                assigned > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
        }, actionWhenFinished: () => ReopenAfterTargeting(map, targets));
    }

    private static void CloseForTargeting()
    {
        Find.WindowStack.WindowOfType<PawnEditorWindow>()?.Close();
        Find.WindowStack.WindowOfType<TrainerWindow>()?.Close();
    }

    private static void ReopenAfterTargeting(Map map, Pawn[] targets)
    {
        if (TrainerUi.CurrentMap == map)
            Find.WindowStack.Add(new PawnEditorWindow(map, targets.FirstOrDefault(pawn => ColonistActions.IsAvailable(pawn, map))));
    }

    private static void TargetCell(Map map, Pawn[] targets, string label, Action<Pawn, IntVec3> apply, Action<string> report)
    {
        CloseForTargeting();
        Messages.Message(label, MessageTypeDefOf.NeutralEvent, false);
        Find.Targeter.BeginTargeting(TargetingParameters.ForCell(), target =>
        {
            if (TrainerUi.CurrentMap != map || !target.Cell.InBounds(map) || !target.Cell.Standable(map)) return;
            int index = 0;
            IntVec3[] cells = GenRadial.RadialCellsAround(target.Cell, 7f, true)
                .Where(cell => cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) is null)
                .Take(targets.Length).ToArray();
            foreach (Pawn pawn in targets)
            {
                if (index >= cells.Length || !ColonistActions.IsAvailable(pawn, map)) continue;
                apply(pawn, cells[index++]);
            }
            Messages.Message($"Assigned destination to {index} colonist(s).", MessageTypeDefOf.NeutralEvent, false);
        }, actionWhenFinished: () => ReopenAfterTargeting(map, targets));
    }

    private static void GroupConfirm(Map map, Pawn[] targets, string label, Action<Pawn> apply, Action<string> report)
    {
        TrainerUi.ConfirmChange($"{label} for {targets.Length} selected colonist(s)?", () =>
        {
            if (TrainerUi.CurrentMap != map) return;
            int count = 0;
            foreach (Pawn target in targets)
            {
                if (!ColonistActions.IsAvailable(target, map)) continue;
                try { apply(target); count++; }
                catch (Exception exception) { Log.Warning($"[RimWorld Trainer] {label}: {exception.Message}"); }
            }
            string message = $"{label}: processed {count} colonist(s).";
            report(message);
            if (count > 0) DashboardSession.Record(message);
        });
    }

    private static void Confirm(Map map, Pawn pawn, string label, Action apply, Action<string> report)
    {
        TrainerUi.ConfirmChange(label, () =>
        {
            if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map))
            {
                report("The colonist is no longer available.");
                return;
            }
            try
            {
                apply();
                report($"{pawn.LabelShortCap}: action applied.");
                DashboardSession.Record(label.TrimEnd('?'));
            }
            catch (Exception exception)
            {
                report($"Action failed: {exception.Message}");
                Log.Warning($"[RimWorld Trainer] {exception}");
            }
        });
    }

    private static void Choose<T>(string title, IEnumerable<T> items, Func<T, string> label, Action<T> select)
    {
        T[] options = items.ToArray();
        if (options.Length == 0)
        {
            Messages.Message("No compatible entries available.", MessageTypeDefOf.RejectInput, false);
            return;
        }
        Find.WindowStack.Add(new PawnOptionWindow(title, options.Select((item, index) =>
            new PawnChoice(index.ToString(), label(item))).ToArray(), index => select(options[int.Parse(index)])));
    }

    private static void Number(string label, float value, float min, float max, Action<float> select) =>
        Find.WindowStack.Add(new PawnNumberWindow(label, value, min, max, select));
}
