using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static class BasicCheatHooks
{
    private static BasicCheats available = BasicCheats.Construction | BasicCheats.Research;
    private static bool installed;

    public static bool Supports(BasicCheats rule) => (available & rule) != 0;

    public static void Install()
    {
        if (installed) return;
        installed = true;
        var harmony = new Harmony("leak1337.rimworldtrainer.basic");
        Register(BasicCheats.GodMode,
            (AccessTools.Method(typeof(Pawn), nameof(Pawn.PreApplyDamage)), nameof(AbsorbDamage), false),
            (AccessTools.Method(typeof(Pawn), nameof(Pawn.Kill)), nameof(PreventDeath), false),
            (AccessTools.Method(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.ShouldBeDead)), nameof(PreventLethalState), false));
        Register(BasicCheats.Food,
            (AccessTools.PropertyGetter(typeof(Need), nameof(Need.CurLevel)), nameof(FullNeed), false));
        if (Supports(BasicCheats.Food)) available |= BasicCheats.Rest;
        Register(BasicCheats.Mood,
            (AccessTools.PropertyGetter(typeof(Need_Mood), nameof(Need_Mood.CurInstantLevel)), nameof(MaximumMood), false));
        if (!Supports(BasicCheats.Food)) available &= ~BasicCheats.Mood;
        Register(BasicCheats.Pain,
            (AccessTools.PropertyGetter(typeof(HediffSet), nameof(HediffSet.PainTotal)), nameof(ZeroPain), false));
        Register(BasicCheats.Crafting,
            (AccessTools.Method(typeof(Toils_Recipe), nameof(Toils_Recipe.DoRecipeWork)), nameof(FinishRecipeWork), true));
        Register(BasicCheats.Carrying,
            (AccessTools.Method(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.MaxStackSpaceEver)), nameof(CarryFullStack), false),
            (AccessTools.Method(typeof(MassUtility), nameof(MassUtility.Capacity), [typeof(Pawn), typeof(StringBuilder)]),
                nameof(UnlimitedMass), false));
        Register(BasicCheats.Disease,
            (AccessTools.Method(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.AddHediff),
                [typeof(Hediff), typeof(BodyPartRecord), typeof(DamageInfo?), typeof(DamageWorker.DamageResult)]),
                nameof(PreventDisease), false));
        Register(BasicCheats.MentalBreaks,
            (AccessTools.PropertyGetter(typeof(MentalBreaker), nameof(MentalBreaker.CanDoRandomMentalBreaks)), nameof(PreventMentalBreak), false),
            (AccessTools.Method(typeof(MentalStateHandler), nameof(MentalStateHandler.TryStartMentalState)), nameof(PreventMoodState), false));
        Register(BasicCheats.Power,
            (AccessTools.Method(typeof(PowerNet), nameof(PowerNet.CurrentEnergyGainRate)), nameof(SupplyPower), true),
            (AccessTools.Method(typeof(GameConditionManager), nameof(GameConditionManager.ElectricityDisabled)),
                nameof(PreventPowerOutage), false));

        void Register(BasicCheats rule, params (MethodBase? Original, string Hook, bool Postfix)[] patches)
        {
            try
            {
                foreach (var (original, hook, postfix) in patches)
                {
                    if (original is null) throw new MissingMethodException(hook);
                    var method = new HarmonyMethod(typeof(BasicCheatHooks), hook);
                    if (postfix) harmony.Patch(original, postfix: method);
                    else harmony.Patch(original, prefix: method);
                }

                available |= rule;
            }
            catch (Exception exception)
            {
                Log.Error($"[RimWorld Trainer] Could not enable {rule}: {exception}");
            }
        }
    }

    private static bool Applies(Pawn? pawn, BasicCheats rule) => pawn is not null &&
        DashboardSession.CurrentSession?.Enabled(rule) == true && BasicCheatRules.IsColonist(pawn);

    private static bool AbsorbDamage(Pawn __instance, ref bool absorbed)
    {
        if (!Applies(__instance, BasicCheats.GodMode) && !PawnProfiles.Enabled(__instance, "combat.god")) return true;
        absorbed = true;
        return false;
    }

    private static bool PreventDeath(Pawn __instance) =>
        !Applies(__instance, BasicCheats.GodMode) && !PawnProfiles.Enabled(__instance, "combat.god") &&
        !PawnProfiles.Enabled(__instance, "health.immortal");

    private static bool PreventLethalState(Pawn ___pawn, ref bool __result)
    {
        if (PreventDeath(___pawn)) return true;
        __result = false;
        return false;
    }

    private static bool FullNeed(Need __instance, Pawn ___pawn, ref float __result)
    {
        BasicCheats rule = __instance switch
        {
            Need_Food => BasicCheats.Food,
            Need_Rest => BasicCheats.Rest,
            Need_Mood => BasicCheats.Mood,
            _ => BasicCheats.None
        };
        if (rule == BasicCheats.None || !Applies(___pawn, rule)) return true;
        __result = __instance.MaxLevel;
        return false;
    }

    private static bool MaximumMood(Need_Mood __instance, Pawn ___pawn, ref float __result)
    {
        if (!Applies(___pawn, BasicCheats.Mood)) return true;
        __result = __instance.MaxLevel;
        return false;
    }

    private static bool ZeroPain(HediffSet __instance, ref float __result)
    {
        if (!Applies(__instance.pawn, BasicCheats.Pain)) return true;
        __result = 0f;
        return false;
    }

    private static void FinishRecipeWork(Toil __result)
    {
        Action<int>? vanillaWork = __result.tickIntervalAction;
        if (vanillaWork is null) return;
        __result.tickIntervalAction = delta =>
        {
            Pawn? worker = __result.actor;
            if (DashboardSession.CurrentSession?.Enabled(BasicCheats.Crafting) == true &&
                worker is not null && (BasicCheatRules.IsColonist(worker) || worker.IsColonyMech || worker.IsSlaveOfColony) &&
                worker.jobs.curDriver is JobDriver_DoBill bill &&
                bill.BillGiver is Building_WorkTable { Faction.IsPlayer: true })
            {
                bill.workLeft = 0f;
            }

            vanillaWork(delta);
        };
    }

    private static bool CarryFullStack(Pawn_CarryTracker __instance, ThingDef td, ref int __result)
    {
        if (!Applies(__instance.pawn, BasicCheats.Carrying) && !PawnProfiles.Enabled(__instance.pawn, "gear.unlimited")) return true;
        __result = td.stackLimit;
        return false;
    }

    private static bool UnlimitedMass(Pawn p, StringBuilder? explanation, ref float __result)
    {
        if (!Applies(p, BasicCheats.Carrying) && !PawnProfiles.Enabled(p, "gear.unlimited")) return true;
        __result = 1_000_000_000f;
        explanation?.AppendLine("RimWorld Trainer: unlimited carrying");
        return false;
    }

    private static bool PreventDisease(Pawn ___pawn, Hediff hediff) =>
        !(hediff.def == HediffDefOf.BloodLoss && PawnProfiles.Enabled(___pawn, "health.noBloodLoss")) &&
        !(IsDependency(hediff) && PawnProfiles.Enabled(___pawn, "health.noDependency")) &&
        (!BasicCheatRules.IsDisease(hediff) || !Applies(___pawn, BasicCheats.Disease));

    internal static bool IsDependency(Hediff condition) => condition is Hediff_ChemicalDependency ||
        condition.def.defName.EndsWith("Withdrawal", StringComparison.OrdinalIgnoreCase);

    private static bool PreventMentalBreak(Pawn ___pawn, ref bool __result)
    {
        if (!Applies(___pawn, BasicCheats.MentalBreaks) && !PawnProfiles.Enabled(___pawn, "mood.noBreaks")) return true;
        __result = false;
        return false;
    }

    private static bool PreventMoodState(Pawn ___pawn, MentalStateDef stateDef, bool causedByMood, ref bool __result)
    {
        if (PawnProfiles.Enabled(___pawn, "work.noFlee") &&
            (stateDef == MentalStateDefOf.PanicFlee || stateDef == MentalStateDefOf.PanicFleeFire))
        {
            __result = false;
            return false;
        }

        if (!Applies(___pawn, BasicCheats.MentalBreaks) && !PawnProfiles.Enabled(___pawn, "mood.noBreaks")) return true;
        if (!causedByMood && !DefDatabase<MentalBreakDef>.AllDefsListForReading.Any(def => def.mentalState == stateDef))
            return true;
        __result = false;
        return false;
    }

    private static void SupplyPower(PowerNet __instance, ref float __result)
    {
        if (DashboardSession.CurrentSession?.Enabled(BasicCheats.Power) == true &&
            __instance.powerComps.Any(comp => comp.parent.Faction == Faction.OfPlayer))
        {
            float demand = __instance.powerComps.Sum(comp => Math.Max(0f, -comp.EnergyOutputPerTick));
            __result = Math.Max(__result, demand + 1f);
        }
    }

    private static bool PreventPowerOutage(Map map, ref bool __result)
    {
        if (!map.IsPlayerHome || DashboardSession.CurrentSession?.Enabled(BasicCheats.Power) != true) return true;
        __result = false;
        return false;
    }
}
