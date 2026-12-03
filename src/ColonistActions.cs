using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal static class ColonistActions
{
    public static bool IsAvailable(Pawn pawn, Map map) =>
        pawn.Spawned && pawn.Map == map && !pawn.Dead && pawn.IsFreeColonist;

    public static int HealableInjuryCount(Pawn pawn) => HealableInjuries(pawn).Count();

    public static int RefillableNeedCount(Pawn pawn) => RefillableNeeds(pawn).Count();

    public static void HealInjuries(Pawn pawn, Map map)
    {
        if (!VerifyTarget(pawn, map))
        {
            return;
        }

        Hediff_Injury[] injuries = HealableInjuries(pawn).ToArray();
        int healed = 0;
        foreach (Hediff_Injury injury in injuries)
        {
            if (!IsAvailable(pawn, map))
            {
                break;
            }

            if (pawn.health.hediffSet.hediffs.Contains(injury))
            {
                injury.Heal(injury.Severity);
                if (injury.Severity <= 0f)
                {
                    healed++;
                }
            }
        }

        string result = $"Healed {healed} temporary injuries for {pawn.LabelShortCap}.";
        if (healed > 0) DashboardSession.Record(result);
        Report(result, pawn);
    }

    public static void RefillNeeds(Pawn pawn, Map map)
    {
        if (!VerifyTarget(pawn, map))
        {
            return;
        }

        int refilled = ApplyNeeds(pawn);
        string result = $"Refilled {refilled} needs for {pawn.LabelShortCap}.";
        if (refilled > 0) DashboardSession.Record(result);
        Report(result, pawn);
    }

    internal static int ApplyNeeds(Pawn pawn)
    {
        int refilled = 0;
        foreach (Need need in RefillableNeeds(pawn))
        {
            float previous = need.CurLevel;
            need.CurLevel = need.MaxLevel;
            if (need.CurLevel > previous)
            {
                refilled++;
            }
        }

        return refilled;
    }

    public static void SetSkillLevel(Pawn pawn, Map map, SkillDef def, int level)
    {
        if (!VerifyTarget(pawn, map))
        {
            return;
        }

        SkillRecord? skill = pawn.skills?.GetSkill(def);
        if (skill is null || skill.TotallyDisabled || level is < SkillRecord.MinLevel or > SkillRecord.MaxLevel)
        {
            Messages.Message("That skill or level is unavailable.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        if (skill.GetLevel(false) == level)
        {
            return;
        }

        int previous = skill.GetLevel(false);
        float progress = skill.xpSinceLastLevel;
        skill.Level = level;
        skill.xpSinceLastLevel = 0f;
        string result = $"Set {pawn.LabelShortCap}'s {def.LabelCap} base level to {level}.";
        DashboardSession.Record(result, () =>
        {
            if (!IsAvailable(pawn, map) || skill.GetLevel(false) != level || skill.xpSinceLastLevel != 0f) return false;
            skill.Level = previous;
            skill.xpSinceLastLevel = progress;
            return true;
        });
        Report(result, pawn);
    }

    public static void SetSkillPassion(Pawn pawn, Map map, SkillDef def, Passion passion)
    {
        if (!VerifyTarget(pawn, map)) return;

        SkillRecord? skill = pawn.skills?.GetSkill(def);
        if (skill is null || skill.TotallyDisabled || passion is not (Passion.None or Passion.Minor or Passion.Major))
        {
            Messages.Message("That skill or passion is unavailable.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        if (skill.passion == passion) return;
        Passion previous = skill.passion;
        skill.passion = passion;
        string result = $"Set {pawn.LabelShortCap}'s {def.LabelCap} passion to {passion.ToString().ToLowerInvariant()}.";
        DashboardSession.Record(result, () =>
        {
            if (!IsAvailable(pawn, map) || skill.passion != passion) return false;
            skill.passion = previous;
            return true;
        });
        Report(result, pawn);
    }

    internal static void HealFreshInjuries(Pawn pawn)
    {
        foreach (Hediff_Injury injury in HealableInjuries(pawn).ToArray())
            injury.Heal(injury.Severity);
    }

    private static IEnumerable<Hediff_Injury> HealableInjuries(Pawn pawn) =>
        pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>()
            .Where(injury => injury.Severity > 0f && !injury.IsPermanent());

    private static IEnumerable<Need> RefillableNeeds(Pawn pawn) =>
        (pawn.needs?.AllNeeds ?? []).Where(need =>
            need is (Need_Food or Need_Rest or Need_Joy or Need_Comfort) && need.CurLevel < need.MaxLevel);

    private static bool VerifyTarget(Pawn pawn, Map map)
    {
        if (TrainerUi.CurrentMap == map && IsAvailable(pawn, map))
        {
            return true;
        }

        Messages.Message("That colonist is no longer available on this map.", MessageTypeDefOf.RejectInput, false);
        return false;
    }

    private static void Report(string message, Pawn pawn) =>
        Messages.Message(message, pawn, MessageTypeDefOf.PositiveEvent, false);
}
