using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

[Flags]
internal enum CombatRules
{
    None = 0, OneHit = 1, RapidFire = 2, PerfectAim = 4, FriendlyFire = 8,
    InstantReload = 16, InfiniteShield = 32, Buildings = 64
}

internal static class CombatPanel
{
    private static readonly (CombatRules Flag, string Title, string Detail)[] Rules =
    [
        (CombatRules.OneHit, "One Hit Kill", "Defeats hostile pawns hit by your combat units."),
        (CombatRules.RapidFire, "Rapid Fire", "Shortens ranged aiming and recovery."),
        (CombatRules.PerfectAim, "Perfect Aim", "Directs aimed projectiles at their target."),
        (CombatRules.FriendlyFire, "No Friendly Fire", "Blocks allied damage to units and buildings."),
        (CombatRules.InstantReload, "Instant Reload", "Removes the reload delay for compatible gear."),
        (CombatRules.InfiniteShield, "Infinite Shield", "Keeps equipped shields charged."),
        (CombatRules.Buildings, "Indestructible Buildings", "Blocks damage to colony structures.")
    ];

    private const float HeadingHeight = 36f;
    private const float ActionsHeight = 116f;
    private static int Columns(float width) => TrainerUi.GridColumns(width, 256f);
    public static float Height(float width) => HeadingHeight + TrainerUi.GridHeight(Rules.Length, Columns(width),
        TrainerUi.ToggleHeight) + TrainerUi.Gap + ActionsHeight;

    internal static void Draw(Rect panel)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        int columns = Columns(panel.width);
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y, panel.width, HeadingHeight - 8f), "Persistent rules");
        Rect rules = new(panel.x, panel.y + HeadingHeight, panel.width,
            TrainerUi.GridHeight(Rules.Length, columns, TrainerUi.ToggleHeight));
        for (int i = 0; i < Rules.Length; i++)
        {
            var (flag, title, detail) = Rules[i];
            bool active = CombatHooks.Enabled(flag);
            Rect card = TrainerUi.GridCell(rules, i, columns, TrainerUi.ToggleHeight);
            if (TrainerUi.ToggleCard(card, title, detail, CombatHooks.Supports(flag), active))
            {
                session.CombatRules ^= flag;
                DashboardSession.Record($"{title} {(active ? "disabled" : "enabled")}.");
            }
        }

        Map? map = TrainerUi.CurrentMap;
        Pawn[] enemies = map is null ? [] : CombatActions.Enemies(map);
        Pawn[] capturable = enemies.Where(CombatActions.CanCapture).ToArray();
        if (Find.Selector.SingleSelectedThing is Pawn selected && capturable.Contains(selected)) capturable = [selected];
        Rect actions = new(panel.x, rules.yMax + TrainerUi.Gap, panel.width, ActionsHeight);
        TrainerUi.DrawCard(actions);
        Rect inner = actions.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(inner.x, inner.y, inner.width, 25f), "Current map");
        TrainerUi.TextAt(new Rect(inner.x, inner.y + 31f, inner.width, 24f),
            map is null ? "Open a colony map." : $"{enemies.Length} visible enemies · {capturable.Length} eligible for capture",
            TrainerUi.TextMuted);
        float button = (inner.width - TrainerUi.Gap) / 2f;
        float buttonY = inner.yMax - TrainerUi.ControlHeight;
        if (TrainerUi.Button(new Rect(inner.x, buttonY, button, TrainerUi.ControlHeight), "Kill all enemies",
                enemies.Length > 0, destructive: true) && map is not null)
            CombatActions.Confirm(map, enemies, capture: false);
        if (TrainerUi.Button(new Rect(inner.xMax - button, buttonY, button, TrainerUi.ControlHeight),
                "Instant capture", capturable.Length > 0) && map is not null)
            CombatActions.Confirm(map, capturable, capture: true);
    }
}
