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

        Report($"Healed {healed} temporary injuries for {pawn.LabelShortCap}.", pawn);
    }

    public static void RefillNeeds(Pawn pawn, Map map)
    {
        if (!VerifyTarget(pawn, map))
        {
            return;
        }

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

        Report($"Refilled {refilled} needs for {pawn.LabelShortCap}.", pawn);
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

        skill.Level = level;
        skill.xpSinceLastLevel = 0f;
        Report($"Set {pawn.LabelShortCap}'s {def.LabelCap} base level to {level}.", pawn);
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
        skill.passion = passion;
        Report($"Set {pawn.LabelShortCap}'s {def.LabelCap} passion to {passion.ToString().ToLowerInvariant()}.", pawn);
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
