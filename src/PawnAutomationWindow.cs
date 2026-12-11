using System.Text.Json;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class PawnAutomationWindow(Map map, Pawn[] targets, Action<string> report) : Window(TrainerUi.WindowDrawing)
{
    private PawnAutomationRule[] rules = [];
    private int selected = -1;
    private PawnRuleTrigger trigger;
    private PawnRuleAction action = PawnRuleAction.RefillAllNeeds;
    private string triggerNeed = "";
    private string actionNeed = "";
    private string threshold = "35";
    private string interval = "600";
    private bool enabled = true;
    private Vector2 scroll;
    private string status = "";
    private bool dirty;

    public override Vector2 InitialSize => new(Math.Min(700, UI.screenWidth), Math.Min(600, UI.screenHeight));

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = true;
        rules = PawnAutomation.Parse(PawnProfiles.Value(targets[0], PawnAutomation.Key) ?? "[]") ?? [];
    }

    public override void DoWindowContents(Rect bounds)
    {
        if (TrainerUi.CurrentMap != map || PawnProfiles.CurrentProfiles is not { } profiles)
        {
            Close();
            return;
        }

        Pawn[] available = targets.Where(pawn => ColonistActions.IsAvailable(pawn, map)).ToArray();
        TrainerUi.WindowTitle(new Rect(0f, 0f, bounds.width - 30f, 30f), "Automation rules");
        TrainerUi.TextAt(new Rect(0f, 35f, bounds.width, 25f),
            $"{targets[0].LabelShortCap} · {rules.Length} rules · {available.Length} selected", TrainerUi.TextMuted);
        TrainerUi.Rule(0f, 62f, bounds.width);
        DrawRules(new Rect(0f, 68f, bounds.width, Math.Max(55f, bounds.height - 313f)));

        float y = Math.Max(130f, bounds.height - 238f);
        float width = (bounds.width - 8f) / 2f;
        TrainerUi.TextAt(new Rect(0f, y - 25f, width, 21f), "Trigger", TrainerUi.TextMuted, GameFont.Tiny);
        TrainerUi.TextAt(new Rect(width + 8f, y - 25f, width, 21f), "Action", TrainerUi.TextMuted, GameFont.Tiny);
        DrawTrigger(x: 0f, y, width, available);
        DrawAction(width + 8f, y, width, available);
        TrainerUi.TextAt(new Rect(0f, y + 84f, 144f, 27f), "Cooldown (game ticks)", TrainerUi.TextMuted);
        interval = TrainerUi.TextField(new Rect(150f, y + 82f, 72f, 29f), interval, 5);
        if (TrainerUi.Button(new Rect(width + 8f, y + 82f, width, 29f), enabled ? "Rule enabled" : "Rule paused", primary: enabled))
            enabled = !enabled;
        DrawButtons(bounds.width, y + 122f);
        if (TrainerUi.Button(new Rect(0f, y + 161f, bounds.width, 32f),
                $"Apply rule list to {available.Length} colonist(s)", dirty && available.Length > 0, true))
        {
            var copy = rules.ToArray();
            if (available.Length > 1)
                TrainerUi.ConfirmChange($"Replace automation rules for {available.Length} colonists with this list?",
                    () => Save(profiles, available, copy));
            else Save(profiles, available, copy);
        }
        TrainerUi.LabelMuted(new Rect(0f, y + 199f, bounds.width, 25f), status);
    }

    private void DrawRules(Rect area)
    {
        const float row = 33f;
        float height = row * rules.Length;
        float width = TrainerUi.ScrollContentWidth(area, height);
        Widgets.BeginScrollView(area, ref scroll, new Rect(0, 0, width, height));
        for (int i = 0; i < rules.Length; i++)
        {
            PawnAutomationRule rule = rules[i];
            string condition = PawnAutomation.NeedsTrigger(rule.Trigger)
                ? $"{NeedName(rule.TriggerNeed)} {(rule.Trigger == PawnRuleTrigger.NeedBelow ? "<" : ">")} {rule.Threshold}%"
                : PawnAutomation.TriggerLabel(rule.Trigger);
            string effect = rule.Action == PawnRuleAction.RefillNeed
                ? $"Fill {NeedName(rule.ActionNeed)}" : PawnAutomation.ActionLabel(rule.Action);
            Rect entry = new(0f, i * row, width, 30f);
            bool marked = selected == i;
            TrainerUi.DrawRow(entry, i, selected: marked, interactive: true);
            float statusWidth = Math.Min(124f, entry.width * 0.30f);
            string detail = $"{condition} → {effect}";
            TrainerUi.TextAt(new Rect(entry.x + 8f, entry.y, entry.width - statusWidth - 16f, entry.height),
                detail, marked ? TrainerUi.Accent : TrainerUi.Ink);
            string timing = rule.Enabled ? $"{rule.Interval:N0} ticks" : "Paused";
            TrainerUi.TextAt(new Rect(entry.xMax - statusWidth, entry.y, statusWidth - 8f, entry.height), timing,
                rule.Enabled ? TrainerUi.TextMuted : TrainerUi.TextWarning, GameFont.Tiny, TextAnchor.MiddleRight);
            TrainerUi.RegisterTooltip(entry, $"{detail} · {timing}");
            if (Widgets.ButtonInvisible(entry))
            {
                selected = i;
                trigger = rule.Trigger;
                action = rule.Action;
                triggerNeed = rule.TriggerNeed;
                actionNeed = rule.ActionNeed;
                threshold = rule.Threshold.ToString();
                interval = rule.Interval.ToString();
                enabled = rule.Enabled;
            }
        }
        TrainerUi.EndScrollView(area, scroll, height);
        if (rules.Length == 0)
            TrainerUi.LabelMuted(new Rect(area.x, area.y, area.width, 27f), "No rules. Choose a trigger and an action below.");
    }

    private void DrawTrigger(float x, float y, float width, Pawn[] available)
    {
        if (TrainerUi.MenuButton(new Rect(x, y, width, 30f), PawnAutomation.TriggerLabel(trigger)))
        {
            PawnEditorWindow.Menu(Enum.GetValues<PawnRuleTrigger>().Select<PawnRuleTrigger, (string, Action?)>(
                value => (PawnAutomation.TriggerLabel(value), () => trigger = value)));
        }
        if (!PawnAutomation.NeedsTrigger(trigger)) return;
        if (TrainerUi.MenuButton(new Rect(x, y + 38f, width - 58f, 29f), NeedName(triggerNeed)))
            PickNeed(available, value => triggerNeed = value);
        threshold = TrainerUi.TextField(new Rect(x + width - 52f, y + 38f, 52f, 29f), threshold, 3);
    }

    private void DrawAction(float x, float y, float width, Pawn[] available)
    {
        if (TrainerUi.MenuButton(new Rect(x, y, width, 30f), PawnAutomation.ActionLabel(action)))
        {
            PawnEditorWindow.Menu(Enum.GetValues<PawnRuleAction>()
                .Where(value => value != PawnRuleAction.ReduceNeuralHeat || ModsConfig.RoyaltyActive)
                .Select<PawnRuleAction, (string, Action?)>(value => (PawnAutomation.ActionLabel(value), () => action = value)));
        }
        if (action == PawnRuleAction.RefillNeed && TrainerUi.MenuButton(new Rect(x, y + 38f, width, 29f), NeedName(actionNeed)))
            PickNeed(available, value => actionNeed = value);
    }

    private void DrawButtons(float width, float y)
    {
        float button = (width - 16f) / 3f;
        bool valid = int.TryParse(interval, out int ticks) && ticks is >= PawnAutomation.MinInterval and <= PawnAutomation.MaxInterval;
        int.TryParse(threshold, out int percent);
        valid &= (!PawnAutomation.NeedsTrigger(trigger) ||
            !string.IsNullOrEmpty(triggerNeed) && int.TryParse(threshold, out _) && percent is >= 0 and <= 100) &&
            (action != PawnRuleAction.RefillNeed || !string.IsNullOrEmpty(actionNeed));
        var pending = new PawnAutomationRule(trigger, action, triggerNeed, actionNeed, Math.Clamp(percent, 0, 100), ticks, enabled);
        if (TrainerUi.Button(new Rect(0f, y, button, 30f), "Add rule", valid && rules.Length < PawnAutomation.Limit))
        {
            rules = [.. rules, pending];
            selected = rules.Length - 1;
            dirty = true;
        }
        if (TrainerUi.Button(new Rect(button + 8f, y, button, 30f), "Update rule", valid && selected >= 0))
        {
            rules[selected] = pending;
            dirty = true;
        }
        if (TrainerUi.Button(new Rect((button + 8f) * 2f, y, button, 30f), "Delete rule", selected >= 0, destructive: true))
        {
            rules = rules.Where((_, index) => index != selected).ToArray();
            selected = -1;
            dirty = true;
        }
    }

    private void Save(PawnProfiles profiles, Pawn[] available, PawnAutomationRule[] copy)
    {
        int count = profiles.Apply(available, PawnAutomation.Key, JsonSerializer.Serialize(copy), locked: false);
        status = count > 0 ? $"Saved automation for {count} colonist(s)." : "No rule changes.";
        if (count > 0) DashboardSession.Record(status);
        report(status);
        dirty = false;
    }

    private static string NeedName(string id) =>
        id.Length == 0 ? "Choose need" : DefDatabase<NeedDef>.GetNamedSilentFail(id)?.LabelCap.ToString() ?? id;

    private static void PickNeed(Pawn[] available, Action<string> selected)
    {
        PawnChoice[] choices = available.SelectMany(pawn => pawn.needs?.AllNeeds ?? []).Select(need => need.def)
            .Distinct().Select(def => new PawnChoice(def.defName, def.LabelCap)).ToArray();
        if (choices.Length != 0) Find.WindowStack.Add(new PawnOptionWindow("Need", choices, selected));
    }
}
