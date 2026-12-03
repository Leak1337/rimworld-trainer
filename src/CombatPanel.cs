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

    internal static void Draw(Rect panel)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y, panel.width, 26f), "Persistent rules");
        for (int i = 0; i < Rules.Length; i++)
        {
            var (flag, title, detail) = Rules[i];
            bool available = CombatHooks.Supports(flag);
            bool active = CombatHooks.Enabled(flag);
            Rect row = new(panel.x, panel.y + 32f + i * 38f, panel.width, 34f);
            TrainerUi.DrawRow(row, i, selected: active, interactive: available);
            float nameWidth = Math.Min(205f, (row.width - 96f) * 0.62f);
            TrainerUi.TextAt(new Rect(row.x + 10f, row.y, row.width >= 480f ? nameWidth : row.width - 108f, row.height),
                title, available ? TrainerUi.Ink : TrainerUi.TextDisabled);
            if (row.width >= 480f)
                TrainerUi.TextAt(new Rect(row.x + nameWidth + 18f, row.y, row.width - nameWidth - 123f, row.height),
                    detail, TrainerUi.TextMuted, GameFont.Tiny);
            Rect toggle = new(row.xMax - 95f, row.y + 3f, 86f, 28f);
            if (TrainerUi.Button(toggle, available ? active ? "On" : "Off" : "Unavailable", available, active))
            {
                session.CombatRules ^= flag;
                DashboardSession.Record($"{title} {(active ? "disabled" : "enabled")}.");
            }
            TrainerUi.RegisterTooltip(row, detail);
        }

        Map? map = TrainerUi.CurrentMap;
        Pawn[] enemies = map is null ? [] : CombatActions.Enemies(map);
        Pawn[] capturable = enemies.Where(CombatActions.CanCapture).ToArray();
        if (Find.Selector.SingleSelectedThing is Pawn selected && capturable.Contains(selected)) capturable = [selected];
        Rect actions = new(panel.x, panel.y + 311f, panel.width, 117f);
        TrainerUi.DrawCard(actions);
        Rect inner = actions.ContractedBy(11f);
        TrainerUi.GroupHeading(new Rect(inner.x, inner.y, inner.width, 25f), "Current map");
        TrainerUi.TextAt(new Rect(inner.x, inner.y + 31f, inner.width, 24f),
            map is null ? "Open a colony map." : $"{enemies.Length} visible enemies · {capturable.Length} eligible for capture",
            TrainerUi.TextMuted);
        float button = (inner.width - 8f) / 2f;
        if (TrainerUi.Button(new Rect(inner.x, inner.yMax - 31f, button, 31f), "Kill all enemies", enemies.Length > 0) && map is not null)
            CombatActions.Confirm(map, enemies, capture: false);
        if (TrainerUi.Button(new Rect(inner.x + button + 8f, inner.yMax - 31f, button, 31f), "Instant capture", capturable.Length > 0) && map is not null)
            CombatActions.Confirm(map, capturable, capture: true);
    }
}
