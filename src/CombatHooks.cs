using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldTrainer;

internal static class CombatHooks
{
    private static CombatRules supported;

    internal static bool Supports(CombatRules rule) => (supported & rule) != 0;
    internal static bool Enabled(CombatRules rule) => Supports(rule) &&
        (DashboardSession.CurrentSession?.CombatRules & rule) == rule;

    internal static void Install()
    {
        var harmony = new Harmony("leak1337.rimworldtrainer.combat");
        Register(CombatRules.OneHit | CombatRules.FriendlyFire | CombatRules.Buildings,
            (AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage)), nameof(FilterDamage), false),
            (AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage)), nameof(FinishLandedHit), true));
        Register(CombatRules.RapidFire,
            (AccessTools.Constructor(typeof(Stance_Warmup), [typeof(int), typeof(LocalTargetInfo), typeof(Verb)]),
                nameof(ShortenWarmup), false),
            (AccessTools.Method(typeof(VerbProperties), nameof(VerbProperties.AdjustedCooldown), [typeof(Verb), typeof(Pawn)]),
                nameof(ShortenRecovery), true),
            (AccessTools.Method(typeof(Verb), "TryCastNextBurstShot"), nameof(ShortenBurst), true));
        Register(CombatRules.PerfectAim,
            (AccessTools.Method(typeof(Projectile), nameof(Projectile.Launch), [typeof(Thing), typeof(Vector3),
                typeof(LocalTargetInfo), typeof(LocalTargetInfo), typeof(ProjectileHitFlags), typeof(bool), typeof(Thing),
                typeof(ThingDef)]), nameof(AimAtTarget), false));
        Register(CombatRules.InstantReload,
            (AccessTools.Method(typeof(JobDriver_Reload), "MakeNewToils"), nameof(RemoveReloadDelay), true));
        Register(CombatRules.InfiniteShield,
            (AccessTools.Method(typeof(CompShield), nameof(CompShield.CompTick)), nameof(RechargeShield), true),
            (AccessTools.Method(typeof(CompShield), nameof(CompShield.PostPreApplyDamage)), nameof(AbsorbShieldHit), false));

        void Register(CombatRules rule, params (MethodBase? Original, string Hook, bool Postfix)[] patches)
        {
            try
            {
                foreach (var (original, hook, postfix) in patches)
                {
                    if (original is null) throw new MissingMethodException(hook);
                    var method = new HarmonyMethod(typeof(CombatHooks), hook);
                    harmony.Patch(original, prefix: postfix ? null : method, postfix: postfix ? method : null);
                }
                supported |= rule;
            }
            catch (Exception exception)
            {
                Log.Error($"[RimWorld Trainer] Could not enable combat rule {rule}: {exception}");
            }
        }
    }

    private static bool FilterDamage(Thing __instance, ref DamageInfo dinfo, ref DamageWorker.DamageResult __result)
    {
        if (dinfo.Amount <= 0f || __instance is not (Pawn or Building)) return true;
        Faction? victim = __instance.Faction;
        Thing? attacker = dinfo.Instigator;
        if (victim?.IsPlayer == true &&
            (__instance is Building && Enabled(CombatRules.Buildings) ||
                Enabled(CombatRules.FriendlyFire) && attacker != __instance && attacker?.Faction is { } source &&
                (source.IsPlayer || source.RelationKindWith(victim) == FactionRelationKind.Ally)))
        {
            __result = new DamageWorker.DamageResult();
            return false;
        }

        if (__instance is Pawn pawn && IsOneHit(pawn, dinfo))
        {
            dinfo.SetIgnoreArmor(true);
            dinfo.SetIgnoreInstantKillProtection(true);
            dinfo.SetAmount(Math.Max(100_000f, dinfo.Amount));
        }

        return true;
    }

    private static bool IsOneHit(Pawn victim, DamageInfo damage) =>
        !victim.Dead && !victim.IsPrisonerOfColony && damage.Def.harmsHealth && Enabled(CombatRules.OneHit) &&
        damage.Instigator is (Pawn or Building_Turret) and { Faction.IsPlayer: true } attacker && victim.HostileTo(attacker);

    private static void FinishLandedHit(Thing __instance, DamageInfo dinfo, DamageWorker.DamageResult __result)
    {
        if (__instance is Pawn pawn && __result is { totalDamageDealt: > 0f } && IsOneHit(pawn, dinfo))
            pawn.Kill(dinfo);
    }

    private static bool FastProjectile(Verb verb) =>
        verb is Verb_LaunchProjectile && verb.Caster?.Faction?.IsPlayer == true && Enabled(CombatRules.RapidFire);

    private static void ShortenWarmup(Verb verb, ref int ticks)
    {
        if (FastProjectile(verb) && ticks > 1) ticks = Math.Max(1, ticks / 4);
    }

    private static void ShortenRecovery(Verb ownerVerb, ref float __result)
    {
        if (FastProjectile(ownerVerb)) __result = Math.Min(__result, Math.Max(1f / 60f, __result * 0.25f));
    }

    private static void ShortenBurst(Verb __instance, ref int ___ticksToNextBurstShot)
    {
        if (FastProjectile(__instance) && ___ticksToNextBurstShot > 1)
            ___ticksToNextBurstShot = Math.Max(1, ___ticksToNextBurstShot / 4);
    }

    private static void AimAtTarget(Thing launcher, ref LocalTargetInfo usedTarget, LocalTargetInfo intendedTarget,
        ref ProjectileHitFlags hitFlags)
    {
        if (launcher.Faction?.IsPlayer != true || !intendedTarget.HasThing || intendedTarget.Thing == launcher ||
            !Enabled(CombatRules.PerfectAim)) return;
        usedTarget = intendedTarget;
        hitFlags = (hitFlags & ProjectileHitFlags.NonTargetWorld) | ProjectileHitFlags.IntendedTarget;
    }

    private static void RemoveReloadDelay(JobDriver_Reload __instance, ref IEnumerable<Toil> __result) =>
        __result = ReloadToils(__instance, __result);

    private static IEnumerable<Toil> ReloadToils(JobDriver_Reload driver, IEnumerable<Toil> toils)
    {
        foreach (Toil toil in toils)
        {
            if (toil.defaultCompleteMode == ToilCompleteMode.Delay &&
                driver.pawn.Faction?.IsPlayer == true && Enabled(CombatRules.InstantReload))
                toil.defaultDuration = Math.Min(1, toil.defaultDuration);
            yield return toil;
        }
    }

    private static void RechargeShield(CompShield __instance, ref float ___energy, ref int ___ticksToReset)
    {
        if (!ProtectShield(__instance)) return;
        ___energy = __instance.parent.GetStatValue(StatDefOf.EnergyShieldEnergyMax);
        ___ticksToReset = -1;
    }

    private static bool AbsorbShieldHit(CompShield __instance, ref DamageInfo dinfo, ref bool absorbed,
        ref float ___energy, ref int ___ticksToReset)
    {
        if (!ProtectShield(__instance)) return true;
        ___energy = __instance.parent.GetStatValue(StatDefOf.EnergyShieldEnergyMax);
        ___ticksToReset = -1;
        if (__instance.ShieldState != ShieldState.Active) return true;
        absorbed = !dinfo.Def.ignoreShields && (dinfo.Def.isRanged || dinfo.Def.isExplosive) && dinfo.Def != DamageDefOf.EMP;
        if (absorbed) __instance.KeepDisplaying();
        return false;
    }

    private static bool ProtectShield(CompShield shield) => Enabled(CombatRules.InfiniteShield) &&
        (shield.parent is Apparel apparel ? apparel.Wearer : shield.parent as Pawn)?.Faction?.IsPlayer == true;
}
