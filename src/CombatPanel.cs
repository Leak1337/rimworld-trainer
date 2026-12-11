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
    private static readonly (CombatRules Flag, TrainerAction Action)[] Rules =
    [
        (CombatRules.OneHit, new("combat-one-hit", "One Hit Kill", "Defeats hostile pawns hit by your combat units.", "damage attack")),
        (CombatRules.RapidFire, new("combat-rapid-fire", "Rapid Fire", "Shortens ranged aiming and recovery.", "warmup burst cooldown")),
        (CombatRules.PerfectAim, new("combat-perfect-aim", "Perfect Aim", "Directs aimed projectiles at their target.", "accuracy projectile")),
        (CombatRules.FriendlyFire, new("combat-friendly-fire", "No Friendly Fire", "Blocks allied damage to units and buildings.", "ally allied damage")),
        (CombatRules.InstantReload, new("combat-instant-reload", "Instant Reload", "Shortens the reload delay for compatible gear.", "ammo ammunition charges")),
        (CombatRules.InfiniteShield, new("combat-infinite-shield", "Infinite Shield", "Keeps equipped shields charged.", "shield belt charge")),
        (CombatRules.Buildings, new("combat-buildings", "Indestructible Buildings", "Blocks damage to colony structures.", "protect walls damage"))
    ];
    private static readonly TrainerAction KillAll = new(ActionIds.KillEnemies, "Kill all enemies",
        "Preview and defeat visible enemies on the active map.", "hostile raid clear");
    private static readonly TrainerAction Capture = new(ActionIds.CaptureEnemies, "Instant capture",
        "Capture eligible visible enemies using free prisoner beds. Selecting one enemy limits the action to that pawn.",
        "prisoner arrest prisoner bed");

    internal static IEnumerable<TrainerAction> Actions
    {
        get
        {
            foreach (var rule in Rules) yield return rule.Action;
            yield return KillAll;
            yield return Capture;
        }
    }

    private const float HeadingHeight = 36f;
    private const float ActionsHeight = 116f;
    private static int Columns(float width) => TrainerUi.GridColumns(width, 256f);
    public static float Height(float width) => HeadingHeight + TrainerUi.GridHeight(Rules.Length, Columns(width),
        TrainerUi.ToggleHeight) + TrainerUi.Gap + ActionsHeight;

    internal static void Draw(Rect panel, ActionControls controls)
    {
        if (DashboardSession.CurrentSession is not { } session) return;
        int columns = Columns(panel.width);
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y, panel.width, HeadingHeight - 8f), "Persistent rules");
        Rect rules = new(panel.x, panel.y + HeadingHeight, panel.width,
            TrainerUi.GridHeight(Rules.Length, columns, TrainerUi.ToggleHeight));
        for (int i = 0; i < Rules.Length; i++)
        {
            var (flag, action) = Rules[i];
            bool active = CombatHooks.Enabled(flag);
            Rect card = TrainerUi.GridCell(rules, i, columns, TrainerUi.ToggleHeight);
            controls.Highlight(action.Id, card);
            if (TrainerUi.ToggleCard(card, action.Name, action.Help, CombatHooks.Supports(flag), active, controls.IsSelected(action.Id)))
            {
                session.CombatRules ^= flag;
                DashboardSession.Record($"{action.Name} {(active ? "disabled" : "enabled")}.");
            }
        }

        Map? map = TrainerUi.CurrentMap;
        Pawn[] enemies = map is null ? [] : CombatActions.Enemies(map);
        Pawn? selected = Find.Selector.SingleSelectedThing as Pawn;
        Pawn[] capturable = CombatActions.CaptureTargets(enemies, selected);
        string? commonBlock = map is null ? "Open a colony map." : enemies.Length == 0 ? "No visible enemies on this map." : null;
        string? captureBlock = commonBlock;
        if (captureBlock is null && capturable.Length == 0)
            captureBlock = selected is not null && enemies.Contains(selected) ? "The selected enemy cannot be captured."
                : "No visible enemy can be captured.";
        if (captureBlock is null && map is not null && !CombatActions.HasCaptureBed(map, capturable))
            captureBlock = "No suitable prisoner bed is free.";
        Rect actions = new(panel.x, rules.yMax + TrainerUi.Gap, panel.width, ActionsHeight);
        TrainerUi.DrawCard(actions);
        Rect inner = actions.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(inner.x, inner.y, inner.width, 25f), "Current map");
        string? blocked = controls.IsSelected(KillAll.Id) ? commonBlock : captureBlock;
        TrainerUi.StatusLine(new Rect(inner.x, inner.y + 31f, inner.width, 24f),
            blocked ?? $"{enemies.Length} visible enemies · {capturable.Length} eligible for capture", warning: blocked is not null);
        float button = (inner.width - TrainerUi.Gap) / 2f;
        float buttonY = inner.yMax - TrainerUi.ControlHeight;
        if (controls.Button(KillAll.Id, new Rect(inner.x, buttonY, button, TrainerUi.ControlHeight), KillAll.Name,
                commonBlock ?? KillAll.Help, enabled: commonBlock is null, destructive: true) && map is not null)
            CombatActions.Confirm(map, enemies, capture: false);
        if (controls.Button(Capture.Id, new Rect(inner.xMax - button, buttonY, button, TrainerUi.ControlHeight), Capture.Name,
                captureBlock ?? Capture.Help, enabled: captureBlock is null) && map is not null)
            CombatActions.Confirm(map, capturable, capture: true);
    }
}
