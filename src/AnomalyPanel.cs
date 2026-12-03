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

    public void Draw(Rect panel, ActionControls controls)
    {
        ResearchManager manager = Find.ResearchManager;
        DrawProject(new Rect(panel.x, panel.y, panel.width, 113f), controls,
            manager, KnowledgeCategoryDefOf.Basic, ActionIds.BasicResearch, BasicAction);
        DrawProject(new Rect(panel.x, panel.y + 125f, panel.width, 113f), controls,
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
        Rect area = panel.ContractedBy(12f);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 22f), category.LabelCap);
        Rect label = new(area.x, area.y + 28f, area.width, 24f);
        TrainerUi.TextAt(label, status, TrainerUi.TextMuted);
        TrainerUi.RegisterTooltip(label, status);
        float width = Math.Min(224f, area.width);
        if (controls.Button(actionId, new Rect(area.xMax - width, area.yMax - 29f, width, 29f), action, ResearchHelp, ready)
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
