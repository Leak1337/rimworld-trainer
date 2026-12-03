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
        string status = project is null ? "Choose a regular project in RimWorld's Research tab."
            : $"{project.LabelCap}  ·  {project.ProgressPercent:P0} complete";
        Widgets.LabelEllipses(new Rect(panel.x, panel.y, panel.width, 28f), status);
        if (project is not null && !ready)
        {
            Widgets.Label(new Rect(panel.x, panel.y + 33f, panel.width, 50f),
                "The project is finished or its research requirements are not met.");
        }

        if (controls.Button(ActionIds.FinishResearch, new Rect(panel.x, panel.y + 91f, 224f, 34f),
                "Finish current project", ResearchHelp, ready) && manager is not null && project is not null)
        {
            TrainerUi.ConfirmChange(
                $"Finish {project.LabelCap}?\n\nResearch progress: {project.ProgressPercent:P0} → 100%.",
                () => FinishResearch(manager, project));
        }
    }

    public void DrawConstruction(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        if (map is null)
        {
            Rect reason = new(panel.x, panel.y, panel.width, 28f);
            controls.HighlightPrerequisite(reason);
            Widgets.Label(reason, "Open a colony map to finish construction.");
            return;
        }

        Thing[] plans = Find.Selector.SelectedObjectsListForReading.OfType<Thing>()
            .Where(thing => Construction.IsOwnedPlan(thing, map))
            .ToArray();
        Pawn? builder = Construction.FindBuilder(map);
        var planStates = plans.Select(plan => (Plan: plan,
            Blocked: builder is null ? "Requires an eligible builder" : Construction.BlockedReason(plan, map, builder)))
            .ToArray();
        Thing[] ready = planStates.Where(state => state.Blocked is null).Select(state => state.Plan).ToArray();
        string status = plans.Length == 0 ? "Select player-owned building blueprints or frames on the map."
            : builder is null ? "A standing colonist who can construct is required."
            : ready.Length == 0 ? "No selected plans are ready. See the reasons below."
            : $"{ready.Length} of {plans.Length} ready  ·  Builder: {builder.LabelShortCap}";
        Widgets.LabelEllipses(new Rect(panel.x, panel.y, panel.width, 29f), status);
        if (controls.Button(ActionIds.FinishConstruction, new Rect(panel.x, panel.y + 38f, 224f, 34f),
                "Finish selected plans", ConstructionHelp, ready.Length > 0) && builder is not null)
        {
            TrainerUi.ConfirmChange(
                $"Finish {ready.Length} of {plans.Length} selected plans with {builder.LabelShortCap}?\n\n" +
                "Eligible plans use up existing deliveries and skip the remaining work and materials.",
                () => Construction.Finish(ready, map, builder));
        }

        if (plans.Length == 0) return;

        const float rowHeight = 27f;
        Rect list = new(panel.x, panel.y + 85f, panel.width, Math.Max(0f, panel.height - 85f));
        float width = list.width - 18f;
        Widgets.BeginScrollView(list, ref constructionScroll, new Rect(0f, 0f, width, plans.Length * rowHeight));
        int first = Math.Max(0, (int)(constructionScroll.y / rowHeight));
        int end = Math.Min(plans.Length, first + (int)Math.Ceiling(list.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            var (plan, blocked) = planStates[i];
            var row = new Rect(0f, i * rowHeight, width, rowHeight);
            float statusX = width * 0.45f;
            Widgets.LabelEllipses(new Rect(row.x, row.y, statusX - 8f, row.height), plan.LabelCap);
            Widgets.LabelEllipses(new Rect(statusX, row.y, row.width - statusX, row.height), blocked ?? "Ready");
        }

        Widgets.EndScrollView();
    }

    private static void FinishResearch(ResearchManager manager, ResearchProjectDef project)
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
            Messages.Message($"Finished {project.LabelCap}.", MessageTypeDefOf.PositiveEvent, false);
        }
    }
}
