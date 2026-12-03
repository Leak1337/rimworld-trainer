using UnityEngine;
using Verse;

namespace RimWorldTrainer;

[Flags]
internal enum BasicCheats
{
    None = 0,
    GodMode = 1 << 0,
    Food = 1 << 1,
    Rest = 1 << 2,
    Mood = 1 << 3,
    Pain = 1 << 4,
    Construction = 1 << 5,
    Research = 1 << 6,
    Crafting = 1 << 7,
    Carrying = 1 << 8,
    Disease = 1 << 9,
    MentalBreaks = 1 << 10,
    Power = 1 << 11
}

internal static class BasicCheatPanel
{
    private sealed record Rule(BasicCheats Flag, string Title, string Description);
    private sealed record RuleGroup(string Title, Rule[] Rules);

    private static readonly RuleGroup[] Groups =
    [
        new("Colonists",
        [
            new(BasicCheats.GodMode, "God Mode", "Protects free colonists from damage and death."),
            new(BasicCheats.Food, "Infinite food", "Keeps colonists fed and maintains a meal reserve."),
            new(BasicCheats.Rest, "No fatigue", "Keeps colonists' rest full."),
            new(BasicCheats.Mood, "Maximum mood", "Keeps colonists' mood full."),
            new(BasicCheats.Pain, "No pain", "Suppresses pain from injuries and illness."),
            new(BasicCheats.Disease, "No diseases", "Prevents and clears illness on free colonists."),
            new(BasicCheats.MentalBreaks, "No mental breaks", "Prevents new mental breaks on free colonists.")
        ]),
        new("Work and utilities",
        [
            new(BasicCheats.Construction, "Instant construction", "Finishes eligible plans on player home maps."),
            new(BasicCheats.Research, "Instant research", "Completes research that meets its requirements."),
            new(BasicCheats.Crafting, "Instant crafting", "Finishes production once ingredients are ready."),
            new(BasicCheats.Carrying, "Unlimited carrying", "Removes normal hauling and caravan weight limits."),
            new(BasicCheats.Power, "Unlimited electricity", "Powers connected colony equipment.")
        ])
    ];

    private const float Gap = 9f;
    private const float RowHeight = 61f;
    private const float HeadingHeight = 34f;
    private const float IntroHeight = 24f;
    private static int Columns(float width) => width >= 725f ? 3 : width >= 480f ? 2 : 1;
    private static int Rows(RuleGroup group, int columns) => (group.Rules.Length + columns - 1) / columns;
    public static float Height(float width) =>
        IntroHeight + Groups.Sum(group => HeadingHeight + Rows(group, Columns(width)) * (RowHeight + Gap));

    public static void Draw(Rect panel)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        TrainerUi.TextAt(new Rect(panel.x, panel.y, panel.width, IntroHeight),
            $"{EnabledCount(session)} active · Saved with this colony", TrainerUi.TextMuted);
        int columns = Columns(panel.width);
        float width = (panel.width - (columns - 1) * Gap) / columns;
        float y = panel.y + IntroHeight;
        foreach (RuleGroup group in Groups)
        {
            TrainerUi.TextAt(new Rect(panel.x, y, panel.width, HeadingHeight - 4f), group.Title, TrainerUi.Ink);
            y += HeadingHeight;
            for (int i = 0; i < group.Rules.Length; i++)
            {
                Rect rect = new(panel.x + i % columns * (width + Gap), y + i / columns * (RowHeight + Gap), width, RowHeight);
                DrawRule(rect, group.Rules[i], session);
            }
            y += Rows(group, columns) * (RowHeight + Gap);
        }
    }

    private static void DrawRule(Rect rect, Rule rule, DashboardSession session)
    {
        bool available = BasicCheatHooks.Supports(rule.Flag);
        bool enabled = session.Enabled(rule.Flag);
        bool hovered = available && Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(rect, hovered ? TrainerUi.Raised : TrainerUi.Surface,
            enabled ? TrainerUi.Accent : TrainerUi.Border);
        if (enabled) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3f, rect.height), TrainerUi.Accent);
        TrainerUi.TextAt(new Rect(rect.x + 11f, rect.y + 8f, rect.width - 68f, 23f),
            rule.Title, available ? TrainerUi.Ink : TrainerUi.TextDisabled);
        Rect state = new(rect.xMax - 45f, rect.y + 8f, 34f, 23f);
        Widgets.DrawBoxSolid(state, enabled ? TrainerUi.AccentSurface : TrainerUi.Canvas);
        TrainerUi.TextAt(state, enabled ? "On" : "Off", enabled ? TrainerUi.Accent : TrainerUi.TextMuted,
            GameFont.Tiny, TextAnchor.MiddleCenter);
        string description = available ? rule.Description : "Unavailable with this RimWorld build.";
        TrainerUi.TextAt(new Rect(rect.x + 11f, rect.y + 34f, rect.width - 22f, 20f),
            description, TrainerUi.TextMuted, GameFont.Tiny);
        TrainerUi.RegisterTooltip(rect, description);
        if (available && Widgets.ButtonInvisible(rect))
        {
            session.BasicRules ^= rule.Flag;
            DashboardSession.Record($"{rule.Title} {(enabled ? "disabled" : "enabled")}.");
        }
    }

    public static int EnabledCount(DashboardSession session) =>
        Groups.Sum(group => group.Rules.Count(rule => session.Enabled(rule.Flag)));
}
