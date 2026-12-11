using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ColonyProjectsPanel
{
    public const string ResearchHelp =
        "Completes the current regular research project immediately. The project still needs its usual prerequisites and facilities.";
    public const string ConstructionHelp =
        "Finishes valid player-owned blueprints and frames selected on this map. Missing materials and work are skipped. Existing deliveries are used up.";

    private Vector2 constructionScroll;

    public void DrawResearch(Rect panel, ActionControls controls)
    {
        ResearchManager? manager = Current.Game is null ? null : Find.ResearchManager;
        ResearchProjectDef? project = manager?.GetProject();
        bool ready = project is { CanStartNow: true };
        Rect card = new(panel.x, panel.y, panel.width, 153f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 25f),
            project?.LabelCap.ToString() ?? "No project selected");
        string status = project is null ? "Select a project in RimWorld’s Research tab." : project.IsFinished
            ? "Research complete." : !ready ? "Research prerequisites are unmet."
            : $"{project.ProgressPercent:P0} complete";
        Rect summary = new(area.x, area.y + 33f, area.width, 24f);
        TrainerUi.StatusLine(summary, status, warning: !ready && project?.IsFinished != true);
        if (!ready) controls.Highlight(ActionIds.FinishResearch, summary);
        if (project is not null)
            TrainerUi.Meter(new Rect(area.x, area.y + 60f, area.width, 6f), project.ProgressPercent, TrainerUi.Accent);
        float buttonWidth = Math.Min(224f, area.width);
        if (controls.Button(ActionIds.FinishResearch, new Rect(area.xMax - buttonWidth, area.yMax - TrainerUi.ControlHeight,
                buttonWidth, TrainerUi.ControlHeight),
                "Finish current project", ResearchHelp, ready, primary: true) && manager is not null && project is not null)
        {
            ConfirmResearch(manager, project);
        }
    }

    internal static void ConfirmResearch(ResearchManager manager, ResearchProjectDef project) =>
        TrainerUi.ConfirmChange($"Finish {project.LabelCap}?\n\nResearch progress: {project.ProgressPercent:P0} → 100%.",
            () => FinishResearch(manager, project));

    public void DrawConstruction(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        if (map is null)
        {
            Rect reason = TrainerUi.StatusCard(panel, "Open a colony map to finish construction.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        Thing[] plans = SelectedPlans(map);
        Pawn? builder = Construction.FindBuilder(map);
        var planStates = plans.Select(plan => (Plan: plan,
            Blocked: builder is null ? "Requires an eligible builder" : Construction.BlockedReason(plan, map, builder)))
            .ToArray();
        Thing[] ready = planStates.Where(state => state.Blocked is null).Select(state => state.Plan).ToArray();
        string status = plans.Length == 0 ? "Select player-owned building blueprints or frames on the map."
            : builder is null ? "A standing colonist who can construct is required."
            : ready.Length == 0 ? "No selected plans are ready. See the reasons below."
            : $"{ready.Length} of {plans.Length} ready  ·  Builder: {builder.LabelShortCap}";
        Rect card = new(panel.x, panel.y, panel.width, 94f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        Rect summary = new(area.x, area.y, area.width, 28f);
        TrainerUi.StatusLine(summary, status, warning: ready.Length == 0);
        if (ready.Length == 0) controls.Highlight(ActionIds.FinishConstruction, summary);
        float buttonWidth = Math.Min(224f, area.width);
        if (controls.Button(ActionIds.FinishConstruction, new Rect(area.xMax - buttonWidth, area.yMax - TrainerUi.ControlHeight,
                buttonWidth, TrainerUi.ControlHeight),
                "Finish selected plans", ConstructionHelp, ready.Length > 0, primary: true) && builder is not null)
        {
            ConfirmConstruction(map, builder, ready, plans.Length);
        }

        if (plans.Length == 0) return;

        const float rowHeight = 30f;
        Rect list = new(panel.x, panel.y + 132f, panel.width, Math.Max(0f, panel.height - 132f));
        float width = TrainerUi.ScrollContentWidth(list, rowHeight * plans.Length);
        DrawColumns(new Rect(list.x, list.y - 27f, width, 24f), "Plan", "Status", heading: true);
        TrainerUi.Rule(list.x, list.y - 2f, width);
        Widgets.BeginScrollView(list, ref constructionScroll, new Rect(0f, 0f, width, plans.Length * rowHeight));
        int first = Math.Max(0, (int)(constructionScroll.y / rowHeight));
        int end = Math.Min(plans.Length, first + (int)Math.Ceiling(list.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            var (plan, blocked) = planStates[i];
            var row = new Rect(0f, i * rowHeight, width, rowHeight);
            TrainerUi.DrawRow(row, i);
            DrawColumns(row, plan.LabelCap, blocked ?? "Ready", ready: blocked is null);
        }

        TrainerUi.EndScrollView(list, constructionScroll, plans.Length * rowHeight);

        static void DrawColumns(Rect row, string label, string status, bool heading = false, bool ready = false)
        {
            float divider = row.width * 0.48f;
            GameFont font = heading ? GameFont.Tiny : GameFont.Small;
            TrainerUi.TextAt(new Rect(row.x + 9f, row.y, divider - 16f, row.height), label,
                heading ? TrainerUi.TextMuted : TrainerUi.Ink, font);
            TrainerUi.TextAt(new Rect(row.x + divider, row.y, row.width - divider - 9f, row.height), status,
                ready ? TrainerUi.Accent : TrainerUi.TextMuted, font);
        }
    }

    internal static Thing[] SelectedPlans(Map map) => Find.Selector.SelectedObjectsListForReading.OfType<Thing>()
        .Where(thing => Construction.IsOwnedPlan(thing, map)).ToArray();

    internal static void ConfirmConstruction(Map map, Pawn builder, Thing[] ready, int selectedCount) =>
        TrainerUi.ConfirmChange(
            $"Finish {ready.Length} of {selectedCount} selected plans with {builder.LabelShortCap}?\n\n" +
            "Eligible plans use up existing deliveries and skip the remaining work and materials.",
            () => Construction.Finish(ready, map, builder));

    internal static void FinishResearch(ResearchManager manager, ResearchProjectDef project)
    {
        if (Current.Game is null || Find.ResearchManager != manager || manager.GetProject() != project ||
            !project.CanStartNow)
        {
            Messages.Message("That research project is no longer ready.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        manager.FinishProject(project, doCompletionDialog: false, doCompletionLetter: false);
        if (project.IsFinished)
        {
            if (manager.IsCurrentProject(project)) manager.StopProject(project);
            string result = $"Finished {project.LabelCap}.";
            DashboardSession.Record(result);
            Messages.Message(result, MessageTypeDefOf.PositiveEvent, false);
        }
    }
}
