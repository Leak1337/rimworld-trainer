using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class AnomalyPanel
{
    public const string BasicAction = "Complete basic research";
    public const string AdvancedAction = "Complete advanced research";
    public const string ResearchHelp =
        "Adds the remaining entity knowledge to the active project in this tier. Normal research requirements apply.";

    private const float ActiveCardHeight = 113f;
    private AnomalyProjectOverview? overview;

    public static float Height(float width) => AnomalyProjectOverview.Height(width) + TrainerUi.Gap + ActiveHeight(width);

    private static float ActiveHeight(float width) =>
        TrainerUi.GridColumns(width, 238f) == 2 ? ActiveCardHeight : 2f * ActiveCardHeight + TrainerUi.Gap;

    public void Draw(Rect panel, ActionControls controls)
    {
        if (Current.Game is null || Find.ResearchManager is not { } manager)
        {
            controls.HighlightPrerequisite(TrainerUi.StatusCard(panel, "Load a colony to browse Anomaly research."));
            return;
        }

        float activeHeight = ActiveHeight(panel.width);
        Rect catalog = new(panel.x, panel.y, panel.width, panel.height - activeHeight - TrainerUi.Gap);
        (overview ??= new AnomalyProjectOverview()).Draw(catalog, controls, manager);
        float activeY = catalog.yMax + TrainerUi.Gap;
        bool split = activeHeight == ActiveCardHeight;
        float activeWidth = split ? (panel.width - TrainerUi.Gap) / 2f : panel.width;
        DrawProject(new Rect(panel.x, activeY, activeWidth, ActiveCardHeight), controls,
            manager, KnowledgeCategoryDefOf.Basic, ActionIds.BasicResearch, BasicAction);
        DrawProject(new Rect(split ? panel.xMax - activeWidth : panel.x,
                split ? activeY : activeY + ActiveCardHeight + TrainerUi.Gap, activeWidth, ActiveCardHeight), controls,
            manager, KnowledgeCategoryDefOf.Advanced, ActionIds.AdvancedResearch, AdvancedAction);
    }

    private static void DrawProject(Rect panel, ActionControls controls, ResearchManager manager, KnowledgeCategoryDef category,
        string actionId, string action)
    {
        ResearchProjectDef? project = manager.GetProject(category);
        float progress = project is null ? 0f : manager.GetKnowledge(project);
        bool ready = project is not null && project.knowledgeCategory == category && project.CanStartNow
            && progress < project.Cost;
        string status = project is null ? $"Select a {category.label} project in the Anomaly research tab."
            : project.IsFinished ? $"{project.LabelCap} is already complete."
            : !ready ? $"{project.LabelCap}  ·  Research requirements unmet"
            : $"{project.LabelCap}  ·  Knowledge: {progress:0.##}/{project.Cost:0.##}";
        TrainerUi.DrawCard(panel);
        Rect area = panel.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 22f), category.LabelCap);
        Rect label = new(area.x, area.y + 28f, area.width, 24f);
        TrainerUi.StatusLine(label, status, warning: !ready && project?.IsFinished != true);
        float width = Math.Min(224f, area.width);
        if (controls.Button(actionId, new Rect(area.xMax - width, area.yMax - TrainerUi.ControlHeight, width, TrainerUi.ControlHeight),
                action, ResearchHelp, ready)
            && project is not null)
        {
            TrainerUi.ConfirmChange(
                $"Complete {project.LabelCap}?\n\nEntity knowledge: {progress:0.##} → {project.Cost:0.##}.",
                () => CompleteProject(manager, category, project));
        }
    }

    internal static void CompleteProject(ResearchManager manager, KnowledgeCategoryDef category, ResearchProjectDef project)
    {
        if (Current.Game is null || Find.ResearchManager != manager || manager.GetProject(category) != project
            || project.knowledgeCategory != category || !project.CanStartNow)
        {
            Messages.Message("That Anomaly research project is no longer ready.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        float remaining = project.Cost - manager.GetKnowledge(project);
        if (remaining > 0f) manager.ApplyKnowledge(category, remaining);
        if (project.IsFinished)
        {
            if (manager.IsCurrentProject(project)) manager.StopProject(project);
            DashboardSession.Record($"Finished {project.LabelCap}.");
            Messages.Message($"Finished {project.LabelCap}.", MessageTypeDefOf.PositiveEvent, false);
        }
    }
}
