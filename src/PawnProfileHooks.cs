using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static class PawnProfileHooks
{
    internal static void Install()
    {
        var harmony = new Harmony("leak1337.rimworldtrainer.pawns");
        Patch(typeof(Thing), nameof(Thing.TakeDamage), nameof(Damage));
        Patch(typeof(HediffSet), "get_PainTotal", nameof(Pain), postfix: true);
        Patch(typeof(HediffSet), "get_BleedRateTotal", nameof(Bleed), postfix: true);
        Patch(typeof(Pawn_AgeTracker), "TickBiologicalAge", nameof(Age));
        Patch(typeof(SkillRecord), nameof(SkillRecord.Interval), nameof(SkillInterval), postfix: true);
        Patch(typeof(SkillRecord), nameof(SkillRecord.Learn), nameof(Learn));
        Patch(typeof(SkillRecord), "get_TotallyDisabled", nameof(SkillDisabled), postfix: true);
        Patch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.GetPriority), nameof(WorkPriority), postfix: true);
        Patch(typeof(Pawn_WorkSettings), "get_WorkGiversInOrderNormal", nameof(WorkGivers), postfix: true);
        Patch(typeof(Pawn_WorkSettings), "get_WorkGiversInOrderEmergency", nameof(WorkGivers), postfix: true);
        Patch(typeof(Need_Beauty), nameof(Need_Beauty.CurrentInstantBeauty), nameof(InstantBeauty), postfix: true);
        Patch(typeof(Pawn), nameof(Pawn.WorkTypeIsDisabled), nameof(WorkDisabled), postfix: true);
        Patch(typeof(Pawn), nameof(Pawn.WorkTagIsDisabled), nameof(WorkDisabled), postfix: true);
        Patch(typeof(Pawn), nameof(Pawn.GetDisabledWorkTypes), nameof(DisabledWorkTypes), postfix: true);
        Patch(typeof(Pawn), "get_CombinedDisabledWorkTags", nameof(DisabledTags), postfix: true);
        Patch(typeof(StatWorker), nameof(StatWorker.GetValue), nameof(Stat), [typeof(StatRequest), typeof(bool)], true);
        Patch(typeof(PawnCapacitiesHandler), nameof(PawnCapacitiesHandler.GetLevel), nameof(Capacity), postfix: true);
        Patch(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), nameof(Quality),
            [typeof(Pawn), typeof(SkillDef), typeof(bool)], true);
        Patch(typeof(Pawn_ApparelTracker), "TakeWearoutDamageForDay", nameof(Wear));
        Patch(typeof(VerbProperties), nameof(VerbProperties.AdjustedRange), nameof(Range), postfix: true);
        Patch(typeof(VerbProperties), nameof(VerbProperties.AdjustedCooldown), nameof(Cooldown), [typeof(Verb), typeof(Pawn)], true);
        Patch(typeof(StunHandler), nameof(StunHandler.StunFor), nameof(Stun));

        void Patch(Type type, string method, string hook, Type[]? parameters = null, bool postfix = false)
        {
            try
            {
                MethodBase original = AccessTools.Method(type, method, parameters) ??
                    throw new MissingMethodException(type.FullName, method);
                var implementation = new HarmonyMethod(typeof(PawnProfileHooks), hook);
                harmony.Patch(original, prefix: postfix ? null : implementation, postfix: postfix ? implementation : null);
            }
            catch (Exception exception)
            {
                Log.Error($"[RimWorld Trainer] Could not install colonist hook {hook}: {exception}");
            }
        }
    }

    private static void Damage(Thing __instance, ref DamageInfo __0)
    {
        if (__0.Amount <= 0f || !__0.Def.harmsHealth || __instance is not Pawn victim) return;
        float multiplier = PawnProfiles.Number(victim, "combat.incoming");
        if (__0.Def == DamageDefOf.Flame || __0.Def == DamageDefOf.Burn)
            multiplier *= PawnProfiles.Number(victim, "combat.fire");

        if (__0.Instigator is Pawn attacker && attacker != victim &&
            (__0.Weapon is not null || __0.Def == DamageDefOf.Blunt || __0.Def == DamageDefOf.Cut || __0.Def == DamageDefOf.Bite))
        {
            multiplier *= PawnProfiles.Number(attacker, __0.Weapon?.IsRangedWeapon == true ? "combat.ranged" : "combat.melee");
            float armor = PawnProfiles.Number(attacker, "combat.penetration");
            if (armor != 1f) ArmorPenetration(ref __0) *= armor;
            if (victim.HostileTo(attacker) && PawnProfiles.Enabled(attacker, "combat.oneHit"))
            {
                __0.SetIgnoreArmor(true);
                __0.SetIgnoreInstantKillProtection(true);
                __0.SetAmount(Math.Max(__0.Amount, 100000f));
                return;
            }
        }

        if (multiplier != 1f) __0.SetAmount(Math.Clamp(__0.Amount * multiplier, 0f, 1000000f));
    }

    private static readonly AccessTools.StructFieldRef<DamageInfo, float> ArmorPenetration =
        AccessTools.StructFieldRefAccess<DamageInfo, float>("armorPenetrationInt");

    private static void Pain(HediffSet __instance, ref float __result) =>
        __result *= PawnProfiles.Number(__instance.pawn, "health.pain");

    private static void Bleed(HediffSet __instance, ref float __result)
    {
        if (PawnProfiles.Enabled(__instance.pawn, "health.noBloodLoss")) __result = 0f;
    }

    private static bool Age(Pawn ___pawn) => !PawnProfiles.Enabled(___pawn, "health.noAge");

    private static bool Learn(SkillRecord __instance, ref float __0)
    {
        Pawn pawn = __instance.Pawn;
        if (PawnProfiles.CurrentProfiles?.Entry(pawn, $"skill.{__instance.def.defName}.level")?.Locked == true &&
            BasicCheatRules.IsColonist(pawn)) return false;
        return __0 >= 0f || !PawnProfiles.Enabled(pawn, "skill.noDecay");
    }

    private static void SkillInterval(SkillRecord __instance)
    {
        int minimum = (int)PawnProfiles.Number(__instance.Pawn, $"skill.{__instance.def.defName}.min", 0);
        if (__instance.GetLevel(false) < minimum &&
            PawnProfiles.CurrentProfiles?.Entry(__instance.Pawn, $"skill.{__instance.def.defName}.level")?.Locked != true)
            __instance.Level = minimum;
    }

    private static void SkillDisabled(SkillRecord __instance, ref bool __result)
    {
        if (__result && PawnProfiles.Enabled(__instance.Pawn, "work.bypass")) __result = false;
    }

    private static void WorkPriority(Pawn ___pawn, WorkTypeDef __0, ref int __result)
    {
        if (PawnWorkAssignment.Assigned(___pawn) is { } activity)
        {
            if (activity.workType == __0 && !___pawn.WorkTypeIsDisabled(__0)) __result = 1;
            return;
        }

        if (PawnProfiles.Value(___pawn, "work.focus") is { Length: > 0 } focus && focus == __0.defName &&
            !___pawn.WorkTypeIsDisabled(__0))
            __result = 1;
    }

    private static void WorkGivers(Pawn ___pawn, ref List<WorkGiver> __result)
    {
        if (PawnWorkAssignment.Assigned(___pawn) is not { } activity || ___pawn.WorkTypeIsDisabled(activity.workType)) return;
        __result = __result.Where(giver => giver.def == activity).ToList();
    }

    private static void InstantBeauty(Pawn ___pawn, ref float __result)
    {
        if (PawnProfiles.Enabled(___pawn, "needs.fullBeauty")) __result = Math.Max(10f, __result);
    }

    private static void WorkDisabled(Pawn __instance, ref bool __result)
    {
        if (__result && PawnProfiles.Enabled(__instance, "work.bypass")) __result = false;
    }

    private static void DisabledWorkTypes(Pawn __instance, ref List<WorkTypeDef> __result)
    {
        if (PawnProfiles.Enabled(__instance, "work.bypass")) __result = [];
    }

    private static void DisabledTags(Pawn __instance, ref WorkTags __result)
    {
        if (PawnProfiles.Enabled(__instance, "work.bypass")) __result = WorkTags.None;
    }

    private static void Stat(StatDef ___stat, StatRequest __0, ref float __result)
    {
        if (__0.Thing is not Pawn pawn || !PawnProfiles.HasProfile(pawn)) return;
        if (PawnFields.TryNumber(PawnProfiles.Value(pawn, $"override.stat.{___stat.defName}"), out float fixedValue))
        {
            __result = fixedValue;
            return;
        }

        __result *= PawnProfiles.Number(pawn, $"stat.{___stat.defName}");
        if (ModsConfig.BiotechActive && ___stat.defName == "MechBandwidth")
            __result += PawnProfiles.Number(pawn, "offset.MechBandwidth", 0f);
        if (___stat.defName == "ToxicResistance")
        {
            float bonus = PawnProfiles.Number(pawn, "offset.ToxicResistance", 0f);
            if (bonus > 0) __result = Math.Min(1f, __result + bonus / 100f);
        }
    }

    private static void Capacity(Pawn ___pawn, PawnCapacityDef __0, ref float __result) =>
        __result *= PawnProfiles.Number(___pawn, $"capacity.{__0.defName}");

    private static void Quality(Pawn __0, ref QualityCategory __result) =>
        __result = (QualityCategory)Math.Clamp((int)__result + (int)PawnProfiles.Number(__0, "work.quality", 0), 0, 6);

    private static bool Wear(Pawn ___pawn) => !PawnProfiles.Enabled(___pawn, "gear.noWear");

    private static void Range(Verb __0, ref float __result)
    {
        if (__0.CasterPawn is { } pawn && !__0.IsMeleeAttack) __result *= PawnProfiles.Number(pawn, "combat.range");
    }

    private static void Cooldown(Verb __0, Pawn __1, ref float __result)
    {
        if (__1 is not null && !__0.IsMeleeAttack) __result *= PawnProfiles.Number(__1, "combat.cooldown");
    }

    private static bool Stun(CompStunnable ___stunnableComp, ref int __0)
    {
        if (___stunnableComp.parent is Pawn pawn)
            __0 = (int)Math.Clamp(__0 * PawnProfiles.Number(pawn, "combat.stun"), 0f, int.MaxValue - 128f);
        return __0 > 0;
    }
}
