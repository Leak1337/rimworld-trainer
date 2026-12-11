using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class AnomalyProjectOverview
{
    public const string Action = "Anomaly project overview";
    public const string Help = "Browse available, locked and completed projects and check their research and discovery requirements.";

    private enum ProjectFilter { All, Available, Locked, Completed }

    private readonly record struct Entry(ResearchProjectDef Project, ProjectFilter State, bool Active);
    private readonly record struct Requirement(string Label, bool Met);

    private readonly ResearchProjectDef[] catalog = DefDatabase<ResearchProjectDef>.AllDefsListForReading
        .Where(project => project.knowledgeCategory is not null)
        .OrderBy(project => project.label, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(project => project.defName, StringComparer.Ordinal)
        .ToArray();

    private ResearchProjectDef? selected;
    private ProjectFilter filter;
    private string query = "";
    private Vector2 projectScroll;
    private Vector2 requirementScroll;

    private static bool Split(float width) => TrainerUi.GridColumns(width, 261f) == 2;
    public static float Height(float width) => Split(width) ? 306f : 400f;

    public void Draw(Rect panel, ActionControls controls, ResearchManager manager)
    {
        TrainerUi.DrawCard(panel);
        Rect area = panel.ContractedBy(TrainerUi.Padding);
        Rect heading = new(area.x, area.y, area.width, 22f);
        TrainerUi.GroupHeading(heading, "Project overview");
        controls.Highlight(ActionIds.AnomalyProjects, heading);
        TrainerUi.RegisterTooltip(heading, Help);

        float filterWidth = Math.Min(146f, area.width * 0.44f);
        Rect filterButton = new(area.xMax - filterWidth, area.y + 49f, filterWidth, 30f);
        Rect search = new(area.x, filterButton.y, filterButton.x - area.x - TrainerUi.Gap, filterButton.height);
        TrainerUi.TextAt(new Rect(search.x, area.y + 25f, search.width, 21f), "Find a project", TrainerUi.TextMuted, GameFont.Tiny);
        string value = TrainerUi.TextField(search, query, 80);
        if (value != query)
        {
            query = value;
            projectScroll = Vector2.zero;
        }

        if (TrainerUi.MenuButton(filterButton, filter == ProjectFilter.All ? "All projects" : filter.ToString()))
        {
            TrainerUi.OpenMenu(Enum.GetValues<ProjectFilter>().Select(state => new TrainerMenuOption(
                state == ProjectFilter.All ? "All projects" : state.ToString(), state == filter ? null : () =>
                {
                    filter = state;
                    projectScroll = Vector2.zero;
                })).ToList());
        }

        string term = query.Trim();
        Entry[] shown = catalog.Where(project => term.Length == 0
                || project.label?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true
                || project.defName.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(project => new Entry(project, GetState(project, manager), manager.IsCurrentProject(project)))
            .Where(entry => filter == ProjectFilter.All || entry.State == filter)
            .OrderBy(entry => entry.State)
            .ToArray();

        if (!shown.Any(entry => entry.Project == selected))
            Select(shown.Length == 0 ? null : shown[0].Project);

        float y = filterButton.yMax + TrainerUi.Gap;
        float height = area.yMax - y;
        bool split = Split(panel.width);
        float listWidth = split ? (area.width - TrainerUi.Gap) * 0.45f : area.width;
        float listHeight = split ? height : height * 0.45f;
        DrawProjects(new Rect(area.x, y, listWidth, listHeight), shown);
        if (selected is not { } project) return;

        Rect details = split
            ? new Rect(area.x + listWidth + TrainerUi.Gap, y, area.width - listWidth - TrainerUi.Gap, height)
            : new Rect(area.x, y + listHeight + TrainerUi.Gap, area.width, height - listHeight - TrainerUi.Gap);
        DrawDetails(details, shown.First(entry => entry.Project == project), manager);
    }

    private void Select(ResearchProjectDef? project)
    {
        selected = project;
        requirementScroll = Vector2.zero;
    }

    private void DrawProjects(Rect list, Entry[] shown)
    {
        if (shown.Length == 0)
        {
            TrainerUi.StatusLine(new Rect(list.x, list.y, list.width, 26f), "No matching projects.");
            return;
        }

        const float rowHeight = 42f;
        float contentHeight = rowHeight * shown.Length;
        float width = TrainerUi.ScrollContentWidth(list, contentHeight);
        Widgets.BeginScrollView(list, ref projectScroll, new Rect(0f, 0f, width, contentHeight));
        int first = Math.Max(0, (int)(projectScroll.y / rowHeight));
        int last = Math.Min(shown.Length, first + (int)Math.Ceiling(list.height / rowHeight) + 1);
        for (int i = first; i < last; i++)
        {
            Entry entry = shown[i];
            Rect row = new(0f, i * rowHeight, width, rowHeight - 2f);
            bool isSelected = entry.Project == selected;
            TrainerUi.DrawRow(row, i, isSelected, interactive: true);
            TrainerUi.TextAt(new Rect(8f, row.y, row.width - 16f, 23f), entry.Project.LabelCap,
                isSelected ? TrainerUi.Accent : TrainerUi.Ink);
            string status = $"{entry.Project.knowledgeCategory.LabelCap}  ·  {Status(entry)}";
            TrainerUi.StatusLine(new Rect(8f, row.y + 21f, row.width - 16f, 18f), status,
                warning: entry.State == ProjectFilter.Locked, font: GameFont.Tiny);
            TrainerUi.RegisterTooltip(row, $"{entry.Project.LabelCap}  ·  {status}");
            if (Widgets.ButtonInvisible(row) && !isSelected) Select(entry.Project);
        }
        TrainerUi.EndScrollView(list, projectScroll, contentHeight);
    }

    private void DrawDetails(Rect area, Entry entry, ResearchManager manager)
    {
        ResearchProjectDef project = entry.Project;
        Rect title = new(area.x, area.y, area.width, 23f);
        TrainerUi.GroupHeading(title, project.LabelCap);
        TrainerUi.RegisterTooltip(title, project.LabelCap);
        TrainerUi.StatusLine(new Rect(area.x, title.yMax + 3f, area.width, 23f),
            $"{Status(entry)}  ·  Knowledge {manager.GetKnowledge(project):0.##}/{project.Cost:0.##}",
            warning: entry.State == ProjectFilter.Locked);
        float y = title.yMax + 28f;
        TrainerUi.TextAt(new Rect(area.x, y, area.width, 22f), "Requirements", TrainerUi.Ink);
        y += 24f;
        Rect viewport = new(area.x, y, area.width, area.yMax - y);
        Requirement[] requirements = Requirements(project, manager).ToArray();
        if (requirements.Length == 0)
        {
            TrainerUi.StatusLine(viewport, "No special requirements.");
            return;
        }

        float width = Math.Max(1f, viewport.width - TrainerUi.ScrollbarSpace);
        using var text = new TextBlock(GameFont.Small, TextAnchor.UpperLeft, newWordWrap: true);
        string[] labels = requirements.Select(requirement => $"{requirement.Label}  ·  {(requirement.Met ? "Met" : "Needed")}").ToArray();
        float[] heights = labels.Select(label => Text.CalcHeight(label, width) + 5f).ToArray();
        float height = heights.Sum();
        Widgets.BeginScrollView(viewport, ref requirementScroll, new Rect(0f, 0f, width, height));
        float top = 0f;
        for (int i = 0; i < requirements.Length; i++)
        {
            TrainerUi.TextAt(new Rect(0f, top, width, heights[i]), labels[i],
                requirements[i].Met ? TrainerUi.TextMuted : TrainerUi.TextWarning, anchor: TextAnchor.UpperLeft, wrap: true);
            top += heights[i];
        }
        TrainerUi.EndScrollView(viewport, requirementScroll, height);
    }

    private static string Status(Entry entry) => entry.Active && entry.State == ProjectFilter.Available
        ? "In progress" : entry.State.ToString();

    private static bool VisibleInPlaystyle(ResearchProjectDef project, ResearchManager manager) =>
        manager.IsCurrentProject(project) || Find.Storyteller.difficulty.AnomalyPlaystyleDef.enableAnomalyContent
        && Find.Storyteller.difficulty.AllowedBy(project.hideWhen);

    private static ProjectFilter GetState(ResearchProjectDef project, ResearchManager manager) => project.IsFinished
        ? ProjectFilter.Completed
        : project.CanStartNow && VisibleInPlaystyle(project, manager) ? ProjectFilter.Available : ProjectFilter.Locked;

    private static IEnumerable<Requirement> Requirements(ResearchProjectDef project, ResearchManager manager)
    {
        if (Find.Anomaly.GenerateMonolith && !Find.EntityCodex.debug_UnhideAllResearch)
            yield return new("Activate the void monolith", Find.Anomaly.HighestLevelReached >= 1);

        if (!Find.EntityCodex.debug_UnhideAllResearch && DefDatabase<EntityCodexEntryDef>.AllDefsListForReading
                .FirstOrDefault(entry => entry.discoveredResearchProjects.NotNullAndContains(project)) is { } discovery)
            yield return new($"Discover {discovery.LabelCap}", Find.EntityCodex.Discovered(discovery));

        foreach (ResearchProjectDef prerequisite in project.prerequisites.OrElseEmptyEnumerable()
                     .Concat(project.hiddenPrerequisites.OrElseEmptyEnumerable()).Distinct())
            yield return new($"Complete {prerequisite.LabelCap}", prerequisite.IsFinished);

        foreach (ThingDef subject in project.requiredAnalyzed.OrElseEmptyEnumerable())
        {
            int id = subject.GetCompProperties<CompProperties_CompAnalyzableUnlockResearch>()?.analysisID ?? -1;
            Find.AnalysisManager.TryGetAnalysisProgress(id, out var details);
            yield return new($"Study {subject.LabelCap}", details?.Satisfied == true);
        }

        if (project.requiredResearchBuilding is { } bench)
        {
            string equipment = string.Join(", ", project.requiredResearchFacilities.OrElseEmptyEnumerable()
                .Select(facility => facility.LabelCap.ToString()).Prepend(bench.LabelCap.ToString()));
            yield return new($"Research setup with {equipment}", project.PlayerHasAnyAppropriateResearchBench);
        }
        if (project.TechprintCount > 0)
            yield return new($"Apply techprints ({project.TechprintsApplied}/{project.TechprintCount})", project.TechprintRequirementMet);
        if (ModsConfig.BiotechActive && project.requiresMechanitor)
            yield return new("Have a mechanitor in the colony", project.PlayerMechanitorRequirementMet);
        if (ModsConfig.OdysseyActive && project.requireGravEngineInspected)
            yield return new("Inspect a grav engine", project.InspectionRequirementsMet);
        if (!VisibleInPlaystyle(project, manager))
            yield return new(Find.Storyteller.difficulty.AnomalyPlaystyleDef.enableAnomalyContent
                ? "Available under current storyteller settings"
                : "Enable Anomaly study in storyteller settings", false);
    }
}
