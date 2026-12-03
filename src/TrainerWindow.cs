using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class TrainerWindow : Window
{
    private enum Section { Items, Colonists, Research, Construction }

    private sealed record ActionLink(Section Section, string Name, string Help, string Keywords);

    private static readonly Section[] Sections = Enum.GetValues<Section>();
    private static readonly ActionLink[] Actions =
    [
        new(Section.Items, "Spawn items", ItemsPanel.SpawnHelp, "give equipment resources material quantity"),
        new(Section.Colonists, "Heal injuries", ColonistPanel.HealHelp, "health wounds treatment"),
        new(Section.Colonists, "Refill needs", ColonistPanel.NeedsHelp, "hunger food rest recreation comfort"),
        new(Section.Colonists, "Set skill level", ColonistPanel.SkillHelp, "xp experience aptitude"),
        new(Section.Research, "Finish current project", ColonyProjectsPanel.ResearchHelp, "unlock technology tech"),
        new(Section.Construction, "Finish selected plans", ColonyProjectsPanel.ConstructionHelp, "build blueprint frames")
    ];

    private readonly ItemsPanel items = new();
    private readonly ColonistPanel colonists = new();
    private readonly ColonyProjectsPanel projects = new();
    private Section activeSection;
    private string actionQuery = "";
    private ActionLink[] actionMatches = [];
    private Vector2 searchScroll;

    public TrainerWindow()
    {
        optionalTitle = "RimWorld Trainer";
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
        forcePause = true;
    }

    public override Vector2 InitialSize => new(Math.Min(900f, UI.screenWidth), Math.Min(620f, UI.screenHeight));

    public override void DoWindowContents(Rect bounds)
    {
        Widgets.LabelEllipses(new Rect(0f, 0f, bounds.width, 22f), $"RimWorld {VersionControl.CurrentVersionStringWithRev}");
        Widgets.LabelEllipses(new Rect(0f, 23f, bounds.width, 22f), $"Active DLCs: {ActiveExpansions()}");
        Widgets.DrawLineHorizontal(0f, 50f, bounds.width);

        float navigationWidth = Math.Min(190f, bounds.width * 0.24f);
        DrawNavigation(new Rect(0f, 62f, navigationWidth, bounds.height - 62f));
        float contentX = navigationWidth + 18f;
        Rect content = new(contentX, 62f, bounds.width - contentX, bounds.height - 62f);
        if (actionQuery.Trim().Length > 0)
        {
            DrawSearchResults(content);
            return;
        }

        DrawHeading(new Rect(content.x, content.y, content.width, 34f), activeSection.ToString());
        Rect panel = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        switch (activeSection)
        {
            case Section.Items:
                // Item-list coordinates are relative to its panel.
                GUI.BeginGroup(panel);
                items.Draw(new Rect(0f, 0f, panel.width, panel.height), () => Close());
                GUI.EndGroup();
                break;
            case Section.Colonists:
                GUI.BeginGroup(panel);
                colonists.Draw(new Rect(0f, 0f, panel.width, panel.height));
                GUI.EndGroup();
                break;
            case Section.Research:
                projects.DrawResearch(panel);
                break;
            case Section.Construction:
                projects.DrawConstruction(panel);
                break;
        }
    }

    private void DrawNavigation(Rect bounds)
    {
        Widgets.DrawBoxSolid(bounds, new Color(0.13f, 0.15f, 0.17f));
        Rect field = new(bounds.x + 8f, bounds.y + 28f, bounds.width - 16f, 30f);
        Widgets.LabelEllipses(new Rect(field.x, bounds.y + 4f, field.width, 24f), "Find a function");
        string query = Widgets.TextField(field, actionQuery, 64);
        TooltipHandler.TipRegion(field, "Search trainer functions across all categories, for example heal, skill, or build.");
        if (query != actionQuery)
        {
            actionQuery = query;
            string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            actionMatches = Actions.Where(action => terms.All(term =>
                $"{action.Name} {action.Section} {action.Keywords}".Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            searchScroll = Vector2.zero;
        }

        for (int i = 0; i < Sections.Length; i++)
        {
            Section section = Sections[i];
            Rect row = new(bounds.x + 6f, field.yMax + 14f + i * 36f, bounds.width - 12f, 34f);
            bool selected = section == activeSection && string.IsNullOrWhiteSpace(actionQuery);
            string help = string.Join("\n", Actions.Where(action => action.Section == section).Select(action => action.Name));
            if (DrawRow(row, section.ToString(), help, selected))
            {
                Navigate(section);
            }
        }
    }

    private void DrawSearchResults(Rect content)
    {
        DrawHeading(new Rect(content.x, content.y, content.width, 34f), "Search results");
        if (actionMatches.Length == 0)
        {
            Widgets.Label(new Rect(content.x, content.y + 43f, content.width, 28f), "No matching functions.");
            return;
        }

        const float rowHeight = 42f;
        Rect viewport = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        float width = viewport.width - 18f;
        Widgets.BeginScrollView(viewport, ref searchScroll, new Rect(0f, 0f, width, rowHeight * actionMatches.Length));
        for (int i = 0; i < actionMatches.Length; i++)
        {
            ActionLink action = actionMatches[i];
            if (DrawRow(new Rect(0f, i * rowHeight, width, rowHeight - 3f),
                $"{action.Name}  ·  {action.Section}", action.Help))
            {
                Navigate(action.Section);
                break;
            }
        }

        Widgets.EndScrollView();
    }

    private void Navigate(Section section)
    {
        activeSection = section;
        actionQuery = "";
        GUI.FocusControl(null);
    }

    private static bool DrawRow(Rect row, string label, string help, bool selected = false)
    {
        if (selected)
        {
            Widgets.DrawBoxSolid(row, new Color(0.25f, 0.31f, 0.27f));
            Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3f, row.height), new Color(0.60f, 0.73f, 0.49f));
        }

        Widgets.DrawHighlightIfMouseover(row);
        Widgets.LabelEllipses(new Rect(row.x + 11f, row.y + (row.height - 24f) / 2f, row.width - 18f, 24f), label);
        TooltipHandler.TipRegion(row, help);
        return Widgets.ButtonInvisible(row);
    }

    private static void DrawHeading(Rect rect, string title)
    {
        GameFont previous = Text.Font;
        Text.Font = GameFont.Medium;
        Widgets.Label(rect, title);
        Text.Font = previous;
    }

    private static string ActiveExpansions()
    {
        List<string> active = [];
        if (ModsConfig.RoyaltyActive) active.Add("Royalty");
        if (ModsConfig.IdeologyActive) active.Add("Ideology");
        if (ModsConfig.BiotechActive) active.Add("Biotech");
        if (ModsConfig.AnomalyActive) active.Add("Anomaly");
        if (ModsConfig.OdysseyActive) active.Add("Odyssey");
        return active.Count == 0 ? "None (base game)" : string.Join(", ", active);
    }
}
