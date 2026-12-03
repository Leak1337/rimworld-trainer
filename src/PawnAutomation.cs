using System.Text.Json;
using RimWorld;
using Verse;

namespace RimWorldTrainer;

internal enum PawnRuleTrigger { Always, Drafted, Undrafted, NeedBelow, NeedAbove, Injured, MentalState }
internal enum PawnRuleAction { RefillNeed, RefillAllNeeds, HealFreshInjuries, RemoveIllness, RecoverMentalState, ReduceNeuralHeat }

internal sealed record PawnAutomationRule(PawnRuleTrigger Trigger, PawnRuleAction Action, string TriggerNeed,
    string ActionNeed, int Threshold, int Interval, bool Enabled);

internal sealed class PawnAutomation
{
    internal const string Key = "automation.rules";
    internal const int Limit = 16;
    internal const int MinInterval = 60;
    internal const int MaxInterval = 60000;

    private sealed record Runtime(string Source, PawnAutomationRule[] Rules, int[] LastRuns);
    private readonly Dictionary<int, Runtime> running = [];

    internal static PawnAutomationRule[]? Parse(string json)
    {
        if (json.Length > 24000) return null;
        try
        {
            var rules = JsonSerializer.Deserialize<PawnAutomationRule[]>(json);
            if (rules is null || rules.Length > Limit || rules.Any(rule => rule is null ||
                !Enum.IsDefined(rule.Trigger) || !Enum.IsDefined(rule.Action) ||
                rule.Threshold is < 0 or > 100 || rule.Interval is < MinInterval or > MaxInterval ||
                rule.TriggerNeed is null or { Length: > 128 } || rule.ActionNeed is null or { Length: > 128 } ||
                NeedsTrigger(rule.Trigger) && rule.TriggerNeed.Length == 0 ||
                rule.Action == PawnRuleAction.RefillNeed && rule.ActionNeed.Length == 0))
                return null;
            return rules;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static bool NeedsTrigger(PawnRuleTrigger trigger) => trigger is PawnRuleTrigger.NeedBelow or PawnRuleTrigger.NeedAbove;

    internal static string? Normalize(string value) =>
        Parse(value) is { } rules ? JsonSerializer.Serialize(rules) : null;

    internal static PawnField Field => new(Key, "Automation", "Automation rules",
        pawn => PawnProfiles.Value(pawn, Key) ?? "[]", Normalize);

    internal static string TriggerLabel(PawnRuleTrigger trigger) => trigger switch
    {
        PawnRuleTrigger.Always => "Always",
        PawnRuleTrigger.Drafted => "While drafted",
        PawnRuleTrigger.Undrafted => "While undrafted",
        PawnRuleTrigger.NeedBelow => "Need below threshold",
        PawnRuleTrigger.NeedAbove => "Need above threshold",
        PawnRuleTrigger.Injured => "Has a fresh injury",
        PawnRuleTrigger.MentalState => "In a mental state",
        _ => trigger.ToString()
    };

    internal static string ActionLabel(PawnRuleAction action) => action switch
    {
        PawnRuleAction.RefillNeed => "Fill a need",
        PawnRuleAction.RefillAllNeeds => "Fill all needs",
        PawnRuleAction.HealFreshInjuries => "Heal fresh injuries",
        PawnRuleAction.RemoveIllness => "Remove illness",
        PawnRuleAction.RecoverMentalState => "End mental state",
        PawnRuleAction.ReduceNeuralHeat => "Clear neural heat",
        _ => action.ToString()
    };

    internal void Tick(Pawn pawn, string json, int ticks)
    {
        if (!running.TryGetValue(pawn.thingIDNumber, out Runtime? runtime) || runtime.Source != json)
        {
            PawnAutomationRule[] rules = Parse(json) ?? [];
            runtime = new Runtime(json, rules, Enumerable.Repeat(int.MinValue, rules.Length).ToArray());
            running[pawn.thingIDNumber] = runtime;
        }

        for (int i = 0; i < runtime.Rules.Length; i++)
        {
            PawnAutomationRule rule = runtime.Rules[i];
            if (!rule.Enabled || (long)ticks - runtime.LastRuns[i] < rule.Interval || !Matches(pawn, rule)) continue;
            runtime.LastRuns[i] = ticks;
            try
            {
                Apply(pawn, rule);
            }
            catch (Exception exception)
            {
                Log.Warning($"[RimWorld Trainer] Automation rule {i + 1} could not run for {pawn}: {exception.Message}");
            }
        }
    }

    internal void Forget(Pawn pawn) => running.Remove(pawn.thingIDNumber);

    private static Need? NeedById(Pawn pawn, string id) =>
        DefDatabase<NeedDef>.GetNamedSilentFail(id) is { } need ? pawn.needs?.TryGetNeed(need) : null;

    private static bool Matches(Pawn pawn, PawnAutomationRule rule) => rule.Trigger switch
    {
        PawnRuleTrigger.Always => true,
        PawnRuleTrigger.Drafted => pawn.Drafted,
        PawnRuleTrigger.Undrafted => !pawn.Drafted,
        PawnRuleTrigger.NeedBelow => NeedById(pawn, rule.TriggerNeed) is { } lower &&
            lower.CurLevelPercentage * 100f < rule.Threshold,
        PawnRuleTrigger.NeedAbove => NeedById(pawn, rule.TriggerNeed) is { } upper &&
            upper.CurLevelPercentage * 100f > rule.Threshold,
        PawnRuleTrigger.Injured => ColonistActions.HealableInjuryCount(pawn) > 0,
        PawnRuleTrigger.MentalState => pawn.MentalState is not null,
        _ => false
    };

    private static void Apply(Pawn pawn, PawnAutomationRule rule)
    {
        switch (rule.Action)
        {
            case PawnRuleAction.RefillNeed:
                if (NeedById(pawn, rule.ActionNeed) is { } need) Fill(pawn, need);
                break;
            case PawnRuleAction.RefillAllNeeds:
                foreach (Need current in pawn.needs?.AllNeeds ?? []) Fill(pawn, current);
                break;
            case PawnRuleAction.HealFreshInjuries:
                ColonistActions.HealFreshInjuries(pawn);
                break;
            case PawnRuleAction.RemoveIllness:
                foreach (Hediff illness in pawn.health.hediffSet.hediffs.Where(BasicCheatRules.IsDisease).ToArray())
                    pawn.health.RemoveHediff(illness);
                break;
            case PawnRuleAction.RecoverMentalState:
                pawn.MentalState?.RecoverFromState();
                break;
            case PawnRuleAction.ReduceNeuralHeat:
                if (ModsConfig.RoyaltyActive &&
                    PawnProfiles.CurrentProfiles?.Entry(pawn, "royalty.heat")?.Locked != true)
                    pawn.psychicEntropy?.RemoveAllEntropy();
                break;
        }
    }

    private static void Fill(Pawn pawn, Need need)
    {
        if (PawnProfiles.CurrentProfiles?.Entry(pawn, $"need.{need.def.defName}")?.Locked != true)
            need.CurLevelPercentage = 1f;
    }
}
